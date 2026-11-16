// Connexions aux API d'un environnement, par le service de connecteurs, comme Power Apps : adresse de l'API dans
// l'environnement et connexion (la première à l'état Connected parmi celles accessibles au compte) lues par l'API Power Apps
// (jeton service.powerapps.com) ; appels avec un jeton apihub.azure.com (Http). Connecteurs d'action : Data/ConnectorClient ;
// tables des connecteurs tabulaires : Data/TabularStore.
using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.Core;

namespace PpCanvas.Data;

sealed class Connections(string environment, TokenCredential credential)
{
    const string Apis = "https://api.powerapps.com/providers/Microsoft.PowerApps/apis";

    readonly HttpClient _powerApps = new(new TokenHandler(credential, "https://service.powerapps.com/.default"));
    // Adresse de la connexion de chaque API (…/apis/<api>/connections/<id>)
    readonly Dictionary<string, Task<string>> _urls = new(StringComparer.Ordinal);

    public HttpClient Http { get; } = new(new TokenHandler(credential, "https://apihub.azure.com/.default"));

    // Adresse de la connexion de l'API (shared_office365users…) : celle de l'app (connection, référence du .msapr) si elle est
    // active dans l'environnement, sinon la première active ; aucune : RejectedException
    public Task<string> UrlAsync(string api, string? connection = null)
    {
        lock (_urls)
            return _urls.TryGetValue($"{api}/{connection}", out var url) ? url : _urls[$"{api}/{connection}"] = ResolveAsync(api, connection);
    }

    async Task<string> ResolveAsync(string api, string? connection)
    {
        var filter = $"api-version=2016-11-01&$filter=environment eq '{environment}'";
        using var info = await GetAsync($"{Apis}/{api}?{filter}");
        var url = info.RootElement.GetProperty("properties").GetProperty("primaryRuntimeUrl").GetString()!.TrimEnd('/');
        using var connections = await GetAsync($"{Apis}/{api}/connections?{filter}");
        var active = connections.RootElement.GetProperty("value").EnumerateArray()
            .Where(c => c.GetProperty("properties").TryGetProperty("statuses", out var statuses)
                && statuses.EnumerateArray().Any(s => s.GetProperty("status").GetString() == "Connected"))
            .Select(c => c.GetProperty("name").GetString()).ToList();
        var id = active.Contains(connection) ? connection : active.FirstOrDefault();
        return id != null ? $"{url}/{id}" : throw new RejectedException(T($"aucune connexion {api} active dans l'environnement"));
    }

    async Task<JsonDocument> GetAsync(string url)
    {
        using var response = await _powerApps.GetAsync(url);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new RejectedException(Message(text) ?? $"{(int)response.StatusCode} {response.ReasonPhrase}");
        return JsonDocument.Parse(text);
    }

    // Message d'une réponse en erreur : error.message (Graph, API Power Apps), message ou Message (service de connecteurs)
    public static string? Message(string text)
    {
        try
        {
            var json = JsonNode.Parse(text);
            return (json?["error"]?["message"] ?? json?["message"] ?? json?["Message"])?.GetValue<string>();
        }
        // Non JSON, ou JSON d'une autre forme (tableau, message non textuel)
        catch (Exception e) when (e is JsonException or InvalidOperationException) { return null; }
    }
}
