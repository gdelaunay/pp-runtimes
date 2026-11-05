// Connecteurs en direct, par le service de connecteurs de l'environnement, comme Power Apps : adresse de l'API dans
// l'environnement et connexion (la première à l'état Connected parmi celles accessibles au compte) lues par l'API Power Apps
// (jeton service.powerapps.com), appels avec un jeton apihub.azure.com. Paramètres de chemin, de requête, d'en-tête, champs
// du corps JSON ; réponse JSON, image en data URI. Réponse en erreur, connecteur sans connexion : RejectedException.
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.Core;
using PpCanvas.Model;

namespace PpCanvas.Data;

sealed class ConnectorClient(string environment, TokenCredential credential) : IConnectorService
{
    const string Apis = "https://api.powerapps.com/providers/Microsoft.PowerApps/apis";

    readonly HttpClient _powerApps = new(new TokenHandler(credential, "https://service.powerapps.com/.default"));
    readonly HttpClient _hub = new(new TokenHandler(credential, "https://apihub.azure.com/.default"));
    // Adresse de la connexion de chaque API (…/apis/<api>/connections/<id>)
    readonly Dictionary<string, Task<string>> _connections = new(StringComparer.Ordinal);

    public async Task<JsonNode?> InvokeAsync(Connector connector, Operation operation, IReadOnlyDictionary<string, JsonNode?> args)
    {
        Task<string> connection;
        lock (_connections)
            if (!_connections.TryGetValue(connector.Api, out connection!)) _connections[connector.Api] = connection = ConnectionAsync(connector);
        var path = operation.Path.Replace("/{connectionId}", "");
        var query = new List<string>();
        var body = new JsonObject();
        var request = new HttpRequestMessage(new HttpMethod(operation.Method), "");
        foreach (var param in operation.Params)
        {
            var value = args.GetValueOrDefault(param.Name);
            // Paramètre absent : valeur par défaut s'il est obligatoire (en-tête Content-Type…), sinon omis
            if (value == null && (param.Default == null || !param.Required)) continue;
            var text = value == null ? param.Default! : value is JsonValue v && v.TryGetValue<string>(out var s) ? s : value.ToJsonString();
            switch (param.In)
            {
                case ParamLocation.Path: path = path.Replace($"{{{param.Name}}}", Uri.EscapeDataString(text)); break;
                case ParamLocation.Query: query.Add($"{Uri.EscapeDataString(param.Name)}={Uri.EscapeDataString(text)}"); break;
                case ParamLocation.Header: request.Headers.TryAddWithoutValidation(param.Name, text); break;
                default: body[param.Name] = value?.DeepClone(); break;
            }
        }
        request.RequestUri = new Uri($"{await connection}{path}{(query.Count > 0 ? "?" + string.Join("&", query) : "")}");
        if (body.Count > 0) request.Content = JsonContent.Create(body);
        using var response = await _hub.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new RejectedException($"{connector.Name}.{operation.Name} : {Message(await response.Content.ReadAsStringAsync()) ?? $"{(int)response.StatusCode} {response.ReasonPhrase}"}");
        if (operation.Response is WadlScalar { Kind: "image" })
            return $"data:{response.Content.Headers.ContentType?.MediaType ?? "image/jpeg"};base64,{Convert.ToBase64String(await response.Content.ReadAsByteArrayAsync())}";
        var content = await response.Content.ReadAsStringAsync();
        return content.Length > 0 ? JsonNode.Parse(content) : null;
    }

    async Task<string> ConnectionAsync(Connector connector)
    {
        var filter = $"api-version=2016-11-01&$filter=environment eq '{environment}'";
        using var api = await GetAsync($"{Apis}/{connector.Api}?{filter}", connector);
        var url = api.RootElement.GetProperty("properties").GetProperty("primaryRuntimeUrl").GetString()!.TrimEnd('/');
        using var connections = await GetAsync($"{Apis}/{connector.Api}/connections?{filter}", connector);
        var id = connections.RootElement.GetProperty("value").EnumerateArray()
            .Where(c => c.GetProperty("properties").TryGetProperty("statuses", out var statuses)
                && statuses.EnumerateArray().Any(s => s.GetProperty("status").GetString() == "Connected"))
            .Select(c => c.GetProperty("name").GetString()).FirstOrDefault();
        return id != null ? $"{url}/{id}" : throw new RejectedException($"{connector.Name} : aucune connexion {connector.Api} active dans l'environnement");
    }

    async Task<JsonDocument> GetAsync(string url, Connector connector)
    {
        using var response = await _powerApps.GetAsync(url);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new RejectedException($"{connector.Name} : {Message(text) ?? $"{(int)response.StatusCode} {response.ReasonPhrase}"}");
        return JsonDocument.Parse(text);
    }

    // Message d'une réponse en erreur : error.message (Graph, API Power Apps), message ou Message (service de connecteurs)
    static string? Message(string text)
    {
        try
        {
            var json = JsonNode.Parse(text);
            return (json?["error"]?["message"] ?? json?["message"] ?? json?["Message"])?.GetValue<string>();
        }
        catch (JsonException) { return null; }
    }
}
