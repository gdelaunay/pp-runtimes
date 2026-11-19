// Connecteurs d'action en direct, par le service de connecteurs de l'environnement (Data/Connections). Paramètres de chemin,
// de requête, d'en-tête, champs du corps JSON ou corps binaire ; réponse JSON, image en data URI. Réponse en erreur, connecteur sans
// connexion : RejectedException.
using System.Text.Json;
using System.Text.Json.Nodes;
using PpCanvas.Model;

namespace PpCanvas.Data;

sealed class ConnectorClient(Connections connections) : IConnectorService
{
    public async Task<JsonNode?> InvokeAsync(Connector connector, Operation operation, IReadOnlyDictionary<string, JsonNode?> args)
    {
        string connection;
        try { connection = await connections.UrlAsync(connector.Api); }
        catch (RejectedException e) { throw new RejectedException($"{connector.Name} : {e.Message}"); }
        var path = operation.Path.Replace("/{connectionId}", "");
        var query = new List<string>();
        var body = new JsonObject();
        byte[]? bytes = null;
        string? contentType = null;
        var request = new HttpRequestMessage(new HttpMethod(operation.Method), "");
        var binary = operation.Params.Any(p => p.In == ParamLocation.Binary);
        foreach (var param in operation.Params)
        {
            var value = args.GetValueOrDefault(param.Name);
            // Paramètre absent : valeur par défaut s'il est obligatoire (en-tête Content-Type…) ou s'il type un corps binaire,
            // sinon omis
            if (value == null && (param.Default == null || !param.Required && !binary)) continue;
            var text = value == null ? param.Default! : value is JsonValue v && v.TryGetValue<string>(out var s) ? s : value.ToJsonString();
            switch (param.In)
            {
                case ParamLocation.Path: path = path.Replace($"{{{param.Name}}}", Uri.EscapeDataString(text)); break;
                case ParamLocation.Query: query.Add($"{Uri.EscapeDataString(param.Name)}={Uri.EscapeDataString(text)}"); break;
                // Content-Type d'un corps binaire : celui du contenu, pas de la requête
                case ParamLocation.Header when binary && param.Name.Equals("Content-Type", StringComparison.OrdinalIgnoreCase): contentType = text; break;
                case ParamLocation.Header: request.Headers.TryAddWithoutValidation(param.Name, text); break;
                case ParamLocation.Binary: bytes = Convert.FromBase64String(text[(text.IndexOf(',') + 1)..]); break;
                default: body[param.Name] = value?.DeepClone(); break;
            }
        }
        request.RequestUri = new Uri($"{connection}{path}{(query.Count > 0 ? "?" + string.Join("&", query) : "")}");
        // Corps de taille connue : le service de connecteurs refuse un corps envoyé en flux (BadGateway)
        if (bytes != null)
        {
            request.Content = new ByteArrayContent(bytes);
            request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType ?? "application/octet-stream");
        }
        else if (body.Count > 0) request.Content = new StringContent(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json");
        using var response = await connections.Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new RejectedException($"{connector.Name}.{operation.Name} : {Connections.Message(await response.Content.ReadAsStringAsync()) ?? $"{(int)response.StatusCode} {response.ReasonPhrase}"}");
        if (operation.Response is WadlScalar { Kind: "image" })
            return $"data:{response.Content.Headers.ContentType?.MediaType ?? "image/jpeg"};base64,{Convert.ToBase64String(await response.Content.ReadAsByteArrayAsync())}";
        var content = await response.Content.ReadAsStringAsync();
        return content.Length > 0 ? JsonNode.Parse(content) : null;
    }
}
