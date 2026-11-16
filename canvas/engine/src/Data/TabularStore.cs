// Table d'un connecteur tabulaire en direct (liste SharePoint, table SQL Server, tableau Excel), par le service de connecteurs
// (Data/Connections), au protocole des connecteurs tabulaires : <BaseUrl>/datasets/<jeu>/tables/<table>/items, adresse lue
// dans le .msapr (Model/Tabular). Lecture : au plus ITableStore.MaxRows lignes sans délégation ; requête déléguée en $filter,
// $orderby et $top, pages suivantes lues par @odata.nextLink ; agrégat délégué ($apply : SQL Server) ; écritures : POST,
// PATCH et DELETE de la ligne, colonnes en lecture seule jamais envoyées ; ligne absente de la source : refus du service, sauf
// à la suppression (`false`). Réponse en erreur : RejectedException, avec le message du service.
// Valeurs au format de ITableStore : colonne record en dictionnaire de ses champs, colonne table en liste.
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using PpCanvas.Model;

namespace PpCanvas.Data;

sealed class TabularStore(Connections connections, DataSource source) : ITableStore
{
    Tabular Table => source.Tabular!;

    // Colonnes lues : typées, hors colonnes système ({Link}…) ; colonnes écrites : celles-ci, hors lecture seule
    readonly List<Column> _columns = [.. source.Columns!.Where(c => c.Type != ColumnType.Untyped &&!c.Name.StartsWith('{'))];

    // Adresse des lignes (ou d'une ligne) ; jeu de données encodé deux fois (EncodeDataset : SharePoint), sinon tel quel
    async Task<string> ItemsAsync(object? key = null, string? options = null)
    {
        string connection;
        try { connection = await connections.UrlAsync(Table.Api, Table.Connection); }
        catch (RejectedException e) { throw new RejectedException($"{source.Name} : {e.Message}"); }
        var dataset = Table.Encode ? Uri.EscapeDataString(Uri.EscapeDataString(Table.Dataset)) : Table.Dataset;
        var query = string.Join("&", new[] { Table.KeyQuery, options }.OfType<string>());
        return $"{connection}{Table.BaseUrl.TrimEnd('/')}/datasets/{dataset}/tables/{Uri.EscapeDataString(Table.Table)}/items"
            + (key == null ? "" : $"/{Id(key)}") + (query.Length > 0 ? $"?{query}" : "");
    }

    static string Id(object key) => key is double n ? n.ToString("R", CultureInfo.InvariantCulture) : Uri.EscapeDataString(key.ToString()!);

    // Relations N-N : non prises en charge par les connecteurs tabulaires (aucune relation, SharePoint/SQL/Excel). Une source
    // tabulaire ne porte pas de colonne N-N ; ce code n'est donc pas atteignable par une formule, erreur explicite s'il l'était.
    public IReadOnlyCollection<object> RelatedKeys(string navigation, object key) => throw Unsupported();
    public Task RelateAsync(string navigation, object key, object relatedKey) => throw Unsupported();
    public Task UnrelateAsync(string navigation, object key, object relatedKey) => throw Unsupported();
    static NotSupportedException Unsupported() => new(T($"relations N-N non prises en charge par un connecteur tabulaire"));

    // Images d'une liste : en URL dans la valeur de la colonne, jamais de SourceImage
    public Task<byte[]?> ImageAsync(object key, string column, bool full) =>
        throw new NotSupportedException(T($"image téléchargée à part non prise en charge par un connecteur tabulaire"));

    public IReadOnlyList<IReadOnlyDictionary<string, object>> Read() => QueryAsync(new TableQuery(null, [], null)).GetAwaiter().GetResult();

    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object>>> QueryAsync(TableQuery query)
    {
        var top = query.Top ?? ITableStore.MaxRows;
        var options = new List<string> { $"$top={top}" };
        if (query.Where != null) options.Add($"$filter={Uri.EscapeDataString(Filter(query.Where))}");
        if (query.OrderBy.Count > 0) options.Add($"$orderby={Uri.EscapeDataString(string.Join(",", query.OrderBy.Select(o => $"{o.Column}{(o.Descending ? " desc" : "")}")))}");
        var rows = new List<IReadOnlyDictionary<string, object>>();
        var first = await ItemsAsync(options: string.Join("&", options));
        for (var url = first; url != null && rows.Count < top;)
        {
            using var json = await SendAsync(new HttpRequestMessage(HttpMethod.Get, url));
            rows.AddRange(json!.RootElement.GetProperty("value").EnumerateArray().Select(Row));
            url = json.RootElement.TryGetProperty("@odata.nextLink", out var next) ? NextPage(first, next.GetString()) : null;
        }
        return rows.Take(top).ToList();
    }

    // Page suivante : suivie avec le jeton seulement sur l'origine de la première (le service ne doit pas l'envoyer ailleurs)
    string? NextPage(string first, string? next)
    {
        if (next == null) return null;
        if (Uri.TryCreate(new Uri(first), next, out var uri) && Uri.Compare(uri, new Uri(first), UriComponents.SchemeAndServer,
                UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0)
            return uri.AbsoluteUri;
        throw new RejectedException(T($"{source.Name} : page suivante hors du service de connecteurs ({uri?.Host ?? next})"));
    }

    // Agrégat d'une colonne ($apply : filtre puis aggregate) ; aucune valeur : 0. Comptages jamais délégués (Execution/Runtime.Delegation)
    public async Task<double> AggregateAsync(TableQuery query, Aggregate aggregate, string? column)
    {
        var filter = query.Where == null ? "" : $"filter({Filter(query.Where)})/";
        var apply = $"{filter}aggregate({column} with {aggregate.ToString().ToLowerInvariant()} as v)";
        using var json = await SendAsync(new HttpRequestMessage(HttpMethod.Get, await ItemsAsync(options: $"$apply={Uri.EscapeDataString(apply)}")));
        return json!.RootElement.GetProperty("value").EnumerateArray().FirstOrDefault() is { ValueKind: JsonValueKind.Object } row
            && row.TryGetProperty("v", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
    }

    string Filter(Condition condition) => condition switch
    {
        All all => $"({string.Join(" and ", all.Conditions.Select(Filter))})",
        // Aucune condition : clé vide, jamais vraie
        Any { Conditions.Count: 0 } => $"{source.PrimaryKey} eq null",
        Any any => $"({string.Join(" or ", any.Conditions.Select(Filter))})",
        Not not => $"not ({Filter(not.Condition)})",
        StartsWith s => $"startswith({s.Column},{Literal(s.Prefix, null)})",
        // OData v4 (/v2 : SQL Server, Excel) : contains ; v3 (SharePoint) : substringof
        Contains c when V4 => $"contains({c.Column},{Literal(c.Text, null)})",
        Contains c => $"substringof({Literal(c.Text, null)},{c.Column})",
        Comparison c => $"{c.Column} {c.Op.ToString().ToLowerInvariant()} {Literal(c.Value, Column(c.Column))}",
        _ => throw new NotSupportedException(condition.ToString()),
    };

    Column? Column(string name) => _columns.FirstOrDefault(c => c.Name == name);

    bool V4 => Table.BaseUrl.TrimEnd('/').Length > 0;

    string Literal(object? value, Column? column) => value switch
    {
        null => "null",
        string s => $"'{s.Replace("'", "''")}'",
        bool b => b ? "true" : "false",
        double n => n.ToString("R", CultureInfo.InvariantCulture),
        DateTime d when column?.Type == ColumnType.Date => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        // Date-heure : littéral ISO en OData v4, datetime'…' en v3
        DateTime d when V4 => $"{(column?.Unzoned == true ? d : d.ToUniversalTime()):yyyy-MM-ddTHH:mm:ss}Z",
        DateTime d => $"datetime'{(column?.Unzoned == true ? d : d.ToUniversalTime()):yyyy-MM-ddTHH:mm:ss}'",
        _ => $"'{value}'",
    };

    public async Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values)
    {
        using var json = await SendAsync(new HttpRequestMessage(HttpMethod.Post, await ItemsAsync()) { Content = Body(values.Where(v => v.Value != null)) });
        return Row(json!.RootElement);
    }

    public async Task UpdateAsync(object key, IReadOnlyDictionary<string, object?> changes) =>
        (await SendAsync(new HttpRequestMessage(HttpMethod.Patch, await ItemsAsync(key)) { Content = Body(changes) }))?.Dispose();

    // Ligne absente (404) : false, sans erreur (le service de connecteurs ne crée pas une ligne par sa clé)
    public async Task<bool> DeleteAsync(object key)
    {
        using var response = await connections.Http.SendAsync(new HttpRequestMessage(HttpMethod.Delete, await ItemsAsync(key)));
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        if (!response.IsSuccessStatusCode) throw Rejected(await response.Content.ReadAsStringAsync(), response);
        return true;
    }

    // Réponse JSON (null si vide) ; erreur du service : RejectedException
    async Task<JsonDocument?> SendAsync(HttpRequestMessage request)
    {
        using var response = await connections.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw Rejected(text, response);
        return text.Length > 0 ? JsonDocument.Parse(text) : null;
    }

    RejectedException Rejected(string text, HttpResponseMessage response) =>
        new($"{source.Name} : {Connections.Message(text) ?? $"{(int)response.StatusCode} {response.ReasonPhrase}"}");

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
        (ColumnType.Text, JsonValueKind.String) => value.GetString(),
        (ColumnType.Number, JsonValueKind.Number) => value.GetDouble(),
        (ColumnType.Boolean, JsonValueKind.True or JsonValueKind.False) => value.GetBoolean(),
        // Date illisible (cellule Excel d'un autre format) : vide
        (ColumnType.DateTime, JsonValueKind.String) when value.TryGetDateTime(out var d) => column.Unzoned ? d : d.ToLocalTime(),
        (ColumnType.Date, JsonValueKind.String) when value.TryGetDateTime(out var d) => d.Date,
        (ColumnType.Record, JsonValueKind.Object) when column.Fields != null => Fields(column.Fields, value),
        (ColumnType.Table, JsonValueKind.Array) when column.Fields != null =>
            value.EnumerateArray().Where(r => r.ValueKind == JsonValueKind.Object).Select(r => (IReadOnlyDictionary<string, object>)Fields(column.Fields, r)).ToList(),
        _ => null,
    };

    // ---- Écriture ----

    // Corps de taille connue : le service de connecteurs refuse un corps envoyé en flux (BadGateway)
    StringContent Body(IEnumerable<KeyValuePair<string, object?>> values)
    {
        var body = new JsonObject();
        foreach (var (name, value) in values)
            if (Column(name) is { ReadOnly: false } column) body[name] = Json(value, column);
        return new StringContent(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json");
    }

    static JsonNode? Json(object? value, Column? column) => value switch
    {
        null => null,
        string s => s,
        double n => n,
        bool b => b,
        DateTime d when column?.Type == ColumnType.Date => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime d when column?.Unzoned == true => d.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
        DateTime d => d.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
        IReadOnlyDictionary<string, object> fields => new JsonObject(fields.Select(f => KeyValuePair.Create(f.Key, Json(f.Value, column?.Fields?.FirstOrDefault(c => c.Name == f.Key))))),
        IEnumerable<IReadOnlyDictionary<string, object>> rows => new JsonArray([.. rows.Select(r => Json(r, column))]),
        _ => JsonValue.Create(value.ToString()),
    };
}
