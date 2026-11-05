// Liste SharePoint en direct, par le service de connecteurs (Data/Connections), au protocole des connecteurs tabulaires
// (OData v3, datasets/<site>/tables/<liste>/items) : lecture, au plus ITableStore.MaxRows éléments sans délégation ; requête
// déléguée en $filter, $orderby et $top, pages suivantes lues par @odata.nextLink ; écritures : POST, PATCH et DELETE de
// l'élément, colonnes en lecture seule jamais envoyées. Réponse en erreur : RejectedException, avec le message du service.
// Valeurs au format de ITableStore : colonne record en dictionnaire de ses champs, clé (ID) en nombre.
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using PpCanvas.Model;

namespace PpCanvas.Data;

sealed class SharePointStore(Connections connections, DataSource source) : ITableStore
{
    Tabular List => source.Tabular!;

    // Colonnes lues : typées, hors colonnes système ({Link}…) ; colonnes écrites : celles-ci, hors lecture seule
    readonly List<Column> _columns = [.. source.Columns!.Where(c => c.Type != "Untyped" && !c.Name.StartsWith('{'))];

    async Task<string> ItemsAsync()
    {
        string connection;
        try { connection = await connections.UrlAsync(List.Api); }
        catch (RejectedException e) { throw new RejectedException($"{source.Name} : {e.Message}"); }
        // Site encodé deux fois, comme Power Apps (EncodeDataset)
        return $"{connection}/datasets/{Uri.EscapeDataString(Uri.EscapeDataString(List.Dataset))}/tables/{Uri.EscapeDataString(List.Table)}/items";
    }

    public IReadOnlyList<IReadOnlyDictionary<string, object>> Read() => QueryAsync(new TableQuery(null, [], null)).GetAwaiter().GetResult();

    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object>>> QueryAsync(TableQuery query)
    {
        var top = query.Top ?? ITableStore.MaxRows;
        var options = new List<string> { $"$top={top}" };
        if (query.Where != null) options.Add($"$filter={Uri.EscapeDataString(Filter(query.Where))}");
        if (query.OrderBy.Count > 0) options.Add($"$orderby={Uri.EscapeDataString(string.Join(",", query.OrderBy.Select(o => $"{o.Column}{(o.Descending ? " desc" : "")}")))}");
        var rows = new List<IReadOnlyDictionary<string, object>>();
        for (var url = $"{await ItemsAsync()}?{string.Join("&", options)}"; url != null && rows.Count < top;)
        {
            using var json = await SendAsync(new HttpRequestMessage(HttpMethod.Get, url));
            rows.AddRange(json!.RootElement.GetProperty("value").EnumerateArray().Select(Row));
            url = json.RootElement.TryGetProperty("@odata.nextLink", out var next) ? next.GetString() : null;
        }
        return rows.Take(top).ToList();
    }

    // Comptages et agrégats : jamais délégués sur une liste (Execution/Runtime.Delegation)
    public Task<double?> AggregateAsync(TableQuery query, Aggregate aggregate, string? column) =>
        throw new NotSupportedException($"{source.Name} : agrégat non délégué sur une liste");

    string Filter(Condition condition) => condition switch
    {
        All all => $"({string.Join(" and ", all.Conditions.Select(Filter))})",
        // Aucune condition : clé vide, jamais vraie
        Any { Conditions.Count: 0 } => $"{source.PrimaryKey} eq null",
        Any any => $"({string.Join(" or ", any.Conditions.Select(Filter))})",
        Not not => $"not ({Filter(not.Condition)})",
        StartsWith s => $"startswith({s.Column},{Literal(s.Prefix)})",
        Contains c => $"substringof({Literal(c.Text)},{c.Column})",
        Comparison c => $"{c.Column} {c.Op.ToString().ToLowerInvariant()} {Literal(c.Value)}",
        _ => throw new NotSupportedException(condition.ToString()),
    };

    static string Literal(object? value) => value switch
    {
        null => "null",
        string s => $"'{s.Replace("'", "''")}'",
        bool b => b ? "true" : "false",
        double n => n.ToString("R", CultureInfo.InvariantCulture),
        DateTime d => $"datetime'{d.ToUniversalTime():yyyy-MM-ddTHH:mm:ss}'",
        _ => $"'{value}'",
    };

    public async Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values)
    {
        using var json = await SendAsync(new HttpRequestMessage(HttpMethod.Post, await ItemsAsync()) { Content = Body(values.Where(v => v.Value != null)) });
        return Row(json!.RootElement);
    }

    public async Task UpdateAsync(object key, IReadOnlyDictionary<string, object?> changes) =>
        (await SendAsync(new HttpRequestMessage(HttpMethod.Patch, $"{await ItemsAsync()}/{Id(key)}") { Content = Body(changes) }))?.Dispose();

    public async Task DeleteAsync(object key) =>
        (await SendAsync(new HttpRequestMessage(HttpMethod.Delete, $"{await ItemsAsync()}/{Id(key)}")))?.Dispose();

    static string Id(object key) => System.Convert.ToInt64(key, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

    // Réponse JSON (null si vide) ; erreur du service : RejectedException
    async Task<JsonDocument?> SendAsync(HttpRequestMessage request)
    {
        using var response = await connections.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new RejectedException($"{source.Name} : {Connections.Message(text) ?? $"{(int)response.StatusCode} {response.ReasonPhrase}"}");
        return text.Length > 0 ? JsonDocument.Parse(text) : null;
    }

    // ---- Lecture ----

    Dictionary<string, object> Row(JsonElement row) => Fields(_columns, row);

    static Dictionary<string, object> Fields(IEnumerable<Column> columns, JsonElement json)
    {
        var result = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var column in columns)
            if (json.TryGetProperty(column.Name, out var value) && value.ValueKind != JsonValueKind.Null && Value(column, value) is { } v)
                result[column.Name] = v;
        return result;
    }

    static object? Value(Column column, JsonElement value) => (column.Type, value.ValueKind) switch
    {
        ("Text", JsonValueKind.String) => value.GetString(),
        ("Number", JsonValueKind.Number) => value.GetDouble(),
        ("Boolean", JsonValueKind.True or JsonValueKind.False) => value.GetBoolean(),
        ("DateTime", JsonValueKind.String) => value.GetDateTime().ToLocalTime(),
        ("Date", JsonValueKind.String) => value.GetDateTime().Date,
        ("Record", JsonValueKind.Object) when column.Fields != null => Fields(column.Fields, value),
        _ => null,
    };

    // ---- Écriture ----

    // Corps de taille connue : le service de connecteurs refuse un corps envoyé en flux (BadGateway)
    StringContent Body(IEnumerable<KeyValuePair<string, object?>> values)
    {
        var body = new JsonObject();
        foreach (var (name, value) in values)
            if (_columns.FirstOrDefault(c => c.Name == name) is { ReadOnly: false } column) body[name] = Json(value);
        return new StringContent(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json");
    }

    static JsonNode? Json(object? value) => value switch
    {
        null => null,
        string s => s,
        double n => n,
        bool b => b,
        DateTime d => d.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
        IReadOnlyDictionary<string, object> fields => new JsonObject(fields.Select(f => KeyValuePair.Create(f.Key, Json(f.Value)))),
        _ => JsonValue.Create(value.ToString()),
    };
}
