// Table Dataverse par la Web API. Lecture : colonnes de l'app ($select), la limite de lignes de l'app sans délégation ;
// requête déléguée en $filter, $orderby et $top, par pages (odata.maxpagesize, @odata.nextLink), comptage et agrégats par
// $apply (ITableStore.MaxAggregateRows lignes au plus), table entière par RetrieveTotalRecordCount.
// Écritures : POST (ligne enregistrée renvoyée), PATCH sans If-Match (upsert : la ligne est créée avec sa clé si elle est
// absente, comme Studio), DELETE ; lookup par @odata.bind, vidé par _x_value: null (AutoDisassociate). Réponse en erreur :
// RejectedException, avec le message du serveur.
// Valeurs au format de ITableStore : choix en libellé (valeurs du .msapr), lookup en Guid (_x_value).
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using PpCanvas.Model;

namespace PpCanvas.Data;

sealed class DataverseStore(HttpClient http, DataSource source, AppData data) : ITableStore
{
    // Colonne et son attribut dans la Web API
    readonly List<(Column Column, string Attribute)> _columns = [.. source.Columns!
        .Where(c => Stored(c.Type))
        .Select(c => (c, c.Type switch
        {
            ColumnType.Lookup => $"_{c.Logical ?? c.Name}_value",
            // Image : sa version seule (vide sans image) ; les octets se téléchargent à part (ImageAsync)
            ColumnType.Image => $"{c.Logical ?? c.Name}_timestamp",
            _ => c.Name,
        }))];

    // Colonne lue par $select : les relations se lisent par navigation, le reste n'est pas lu (fichier, type inconnu ;
    // Record et Table : connecteurs tabulaires seulement)
    static bool Stored(ColumnType type) => type switch
    {
        ColumnType.Text or ColumnType.Number or ColumnType.Boolean or ColumnType.Guid or ColumnType.Date or ColumnType.DateTime
            or ColumnType.Choice or ColumnType.Choices or ColumnType.Lookup or ColumnType.Image => true,
        ColumnType.File or ColumnType.Untyped or ColumnType.Relation or ColumnType.ManyToMany or ColumnType.Record or ColumnType.Table
            or ColumnType.Attachments => false,
    };

    string Select => string.Join(",", _columns.Select(c => c.Attribute));

    // Pages de 5000 lignes au plus (celles de Dataverse), jusqu'à la limite
    public IReadOnlyList<IReadOnlyDictionary<string, object>> Read(int limit)
    {
        var rows = new List<IReadOnlyDictionary<string, object>>();
        for (var path = $"{source.EntitySet}?$select={Select}"; path != null && rows.Count < limit;)
        {
            using var json = Get(path, Math.Min(limit - rows.Count, 5000));
            rows.AddRange(json.RootElement.GetProperty("value").EnumerateArray().Select(Row));
            path = NextPage(json);
        }
        return rows.Take(limit).ToList();
    }

    // Pages par Prefer: odata.maxpagesize, suivante par @odata.nextLink (jeton : le lien) ; nombre de lignes fixé : $top
    public async Task<Page> QueryAsync(TableQuery query, int size, string? next = null)
    {
        var path = next;
        if (path == null)
        {
            path = $"{source.EntitySet}?$select={Select}{Where(query)}{(query.Top is { } top ? $"&$top={top}" : "")}";
            if (query.OrderBy.Count > 0) path += $"&$orderby={string.Join(",", query.OrderBy.Select(o => $"{Attribute(o.Column)}{(o.Descending ? " desc" : "")}"))}";
        }
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (query.Top == null) request.Headers.Add("Prefer", $"odata.maxpagesize={size}");
        using var json = await Json(request);
        return new Page([.. json!.RootElement.GetProperty("value").EnumerateArray().Select(Row)], query.Top == null ? NextPage(json) : null);
    }

    // Page suivante : lien absolu (Dataverse) ou relatif à la racine du service (Dataworld), suivi sur l'hôte du service
    // seulement (le jeton d'accès ne doit pas partir ailleurs)
    string? NextPage(JsonDocument json)
    {
        if (!json.RootElement.TryGetProperty("@odata.nextLink", out var next) || next.GetString() is not { } link) return null;
        var uri = new Uri(http.BaseAddress!, link);
        if (Uri.Compare(uri, http.BaseAddress, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) != 0)
            throw new RejectedException(T($"{source.Name} : page suivante hors de l'environnement ({uri.Host})"));
        return uri.AbsoluteUri;
    }

    // Colonne vide écartée par le filtre, moyenne d'après la somme et le nombre de lignes restantes, tronquée pour une colonne
    // entière comme celle de Dataverse
    public async Task<double> AggregateAsync(TableQuery query, Aggregate aggregate, string? column)
    {
        // Table entière : décompte que Dataverse tient en cache, sans plafond, peut-être en retard (relevé : 0 pour une table
        // récente, comme au player)
        if (aggregate == Aggregate.Count && query.Where == null && query.Top == null)
        {
            using var total = await Json(new HttpRequestMessage(HttpMethod.Get, $"RetrieveTotalRecordCount(EntityNames=[\"{source.LogicalName}\"])"));
            var counts = total!.RootElement.GetProperty("EntityRecordCountCollection");
            return counts.GetProperty("Values").EnumerateArray().Select(v => v.GetDouble()).FirstOrDefault();
        }
        var where = column == null ? query.Where : new All([.. query.Where == null ? [] : new[] { query.Where }, new Comparison(column, Op.Ne, null)]);
        var value = aggregate switch
        {
            Aggregate.Sum or Aggregate.Average => $"{Attribute(column!)} with sum as v,",
            Aggregate.Min or Aggregate.Max => $"{Attribute(column!)} with {aggregate.ToString().ToLowerInvariant()} as v,",
            _ => "",
        };
        var filter = where == null ? "" : $"filter({Uri.EscapeDataString(Filter(where))})/";
        using var json = await Json(new HttpRequestMessage(HttpMethod.Get, $"{source.EntitySet}?$apply={filter}aggregate({value}$count as n)"));
        var row = json!.RootElement.GetProperty("value")[0];
        var count = row.GetProperty("n").GetDouble();
        if (aggregate == Aggregate.Count) return Math.Min(count, query.Top ?? int.MaxValue);
        if (count == 0) return 0;
        var v = row.GetProperty("v").GetDouble();
        if (aggregate != Aggregate.Average) return v;
        return source.Columns!.First(c => c.Name == column).Integer ? Math.Truncate(v / count) : v / count;
    }

    string Where(TableQuery query) => query.Where == null ? "" : $"&$filter={Uri.EscapeDataString(Filter(query.Where))}";

    string Filter(Condition condition) => condition switch
    {
        All all => $"({string.Join(" and ", all.Conditions.Select(Filter))})",
        // Aucune condition : clé vide, jamais vraie ($filter=false est refusé)
        Any { Conditions.Count: 0 } => $"{source.PrimaryKey} eq null",
        Any any => $"({string.Join(" or ", any.Conditions.Select(Filter))})",
        Not not => $"not ({Filter(not.Condition)})",
        StartsWith s => $"startswith({Attribute(s.Column)},{Literal(Column(s.Column), s.Prefix)})",
        Contains c => $"contains({Attribute(c.Column)},{Literal(Column(c.Column), c.Text)})",
        Comparison c =>
            $"{Attribute(c.Column)} {c.Op.ToString().ToLowerInvariant()} {(c.Value == null ? "null" : Literal(Column(c.Column), c.Value))}",
        _ => throw new NotSupportedException(condition.ToString()),
    };

    string Attribute(string column) => _columns.First(c => c.Column.Name == column).Attribute;

    // Littéral OData : texte entre apostrophes, le reste comme dans le corps d'une écriture, sans guillemets
    string Literal(Column column, object value) => column.Type == ColumnType.Text && value is string text
        ? $"'{text.Replace("'", "''")}'"
        : Json(column, value) is JsonValue v && v.TryGetValue<string>(out var s) ? s : Json(column, value)!.ToJsonString();

    public async Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"{source.EntitySet}?$select={Select}") { Content = Body(values.Where(v => v.Value != null)) };
        request.Headers.Add("Prefer", "return=representation");
        using var json = await Json(request);
        return Row(json!.RootElement);
    }

    // Un seul PATCH, sans If-Match : une ligne absente est créée avec sa clé (upsert, comme Studio). Lookup vidé :
    // "_<lookup>_value": null avec l'en-tête AutoDisassociate, comme le player (relevé)
    public async Task UpdateAsync(object key, IReadOnlyDictionary<string, object?> changes)
    {
        if (changes.Count == 0) return;
        var request = new HttpRequestMessage(HttpMethod.Patch, $"{source.EntitySet}({key})") { Content = Body(changes) };
        if (changes.Any(c => c.Value == null && Column(c.Key).Type == ColumnType.Lookup)) request.Headers.Add("AutoDisassociate", "true");
        (await SendAsync(request)).Json?.Dispose();
    }

    // Image d'une ligne : GET <set>(<id>)/<colonne>/$value, miniature par défaut, format réel avec ?size=full. Colonne qui ne
    // garde pas le format réel (CanStoreFullImage faux) : 204, pas d'image (le player n'affiche rien, relevé)
    public Task<byte[]?> ImageAsync(object key, string column, bool full) =>
        DownloadAsync($"{source.EntitySet}({key})/{Column(column).Logical ?? column}/$value{(full ? "?size=full" : "")}");

    async Task<byte[]?> DownloadAsync(string path)
    {
        using var response = await http.SendAsync(new HttpRequestMessage(HttpMethod.Get, path));
        if (response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotFound) return null;
        var bytes = await response.Content.ReadAsByteArrayAsync();
        if (!response.IsSuccessStatusCode) throw new RejectedException(Message(System.Text.Encoding.UTF8.GetString(bytes), response));
        return bytes.Length > 0 ? bytes : null;
    }

    public async Task<bool> DeleteAsync(object key) =>
        (await SendAsync(new HttpRequestMessage(HttpMethod.Delete, $"{source.EntitySet}({key})"), absent: true)).Found;

    // ---- Relations N-N : lecture par navigation, association et dissociation par $ref (Web API) ----

    // Table de l'autre côté d'une colonne N-N (propriété de navigation = Column.Name)
    Column Many(string navigation) => source.Columns!.First(c => c.Type == ColumnType.ManyToMany && c.Name == navigation);

    DataSource Other(string navigation) =>
        data.Sources.First(s => string.Equals(s.LogicalName, Many(navigation).Targets![0], StringComparison.OrdinalIgnoreCase));

    // Clés des lignes liées : GET <set>(<id>)/<navigation>?$select=<clé>, comme une lecture
    public IReadOnlyCollection<object> RelatedKeys(string navigation, object key, int limit)
    {
        var pk = Other(navigation).PrimaryKey!;
        using var json = Get($"{source.EntitySet}({key})/{navigation}?$select={pk}", Math.Min(limit, 5000));
        return [.. json.RootElement.GetProperty("value").EnumerateArray()
            .Where(r => r.TryGetProperty(pk, out var id) && id.ValueKind != JsonValueKind.Null)
            .Select(r => (object)r.GetProperty(pk).GetGuid())];
    }

    // Association : POST <set>(<id>)/<navigation>/$ref, { "@odata.id": "<autre>(<id>)" }. Déjà présente : la Web API répond 412,
    // le player n'en fait pas une erreur (relevé) : sans effet
    public async Task RelateAsync(string navigation, object key, object relatedKey)
    {
        var other = Other(navigation);
        using var response = await http.SendAsync(new HttpRequestMessage(HttpMethod.Post, $"{source.EntitySet}({key})/{navigation}/$ref")
        {
            Content = JsonContent.Create(new Dictionary<string, string> { ["@odata.id"] = $"{other.EntitySet}({relatedKey})" }),
        });
        if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.PreconditionFailed) return;
        throw new RejectedException(Message(await response.Content.ReadAsStringAsync(), response));
    }

    // Dissociation : DELETE <set>(<id>)/<navigation>(<idAutre>)/$ref (absente : 204, sans effet)
    public async Task UnrelateAsync(string navigation, object key, object relatedKey) =>
        (await SendAsync(new HttpRequestMessage(HttpMethod.Delete, $"{source.EntitySet}({key})/{navigation}({relatedKey})/$ref"))).Json?.Dispose();

    // ---- Pièces jointes : notes (annotation) avec document, liées à la ligne (relevé au player) ----

    // Notes de la ligne qui portent un document, les plus anciennes d'abord. AbsoluteUri : la forme du player (Web API v9.0)
    public IReadOnlyList<SourceAttachment> Attachments(object key)
    {
        using var json = Get($"annotations?$select=annotationid,filename&$filter=_objectid_value eq {key} and isdocument eq true&$orderby=createdon", 5000);
        var root = http.BaseAddress!.GetLeftPart(UriPartial.Authority);
        return [.. json.RootElement.GetProperty("value").EnumerateArray().Select(n =>
        {
            var id = n.GetProperty("annotationid").GetString()!;
            return new SourceAttachment(id, n.GetProperty("filename").GetString() ?? "",
                $"{root}/api/data/v9.0/annotations%28{id}%29?%24select=documentbody%2Cmimetype");
        })];
    }

    // Nouvelle note : sujet et nom du fichier, type, contenu en base64, liée à la ligne (comme le player)
    public async Task AttachAsync(object key, string name, string contentType, byte[] content)
    {
        var body = new JsonObject
        {
            ["subject"] = name,
            ["filename"] = name,
            ["mimetype"] = contentType,
            ["documentbody"] = Convert.ToBase64String(content),
            [$"objectid_{source.LogicalName}@odata.bind"] = $"/{source.EntitySet}({key})",
        };
        (await SendAsync(new HttpRequestMessage(HttpMethod.Post, "annotations") { Content = JsonContent.Create(body) })).Json?.Dispose();
    }

    // Retrait : la note reste, vidée de son document (relevé au player : filename vide, isdocument faux)
    public async Task DetachAsync(object key, string id) =>
        (await SendAsync(new HttpRequestMessage(HttpMethod.Patch, $"annotations({id})")
        {
            Content = JsonContent.Create(new JsonObject { ["documentbody"] = null, ["filename"] = null }),
        })).Json?.Dispose();

    // Réponse JSON (null si vide) ; erreur du serveur : RejectedException. Found : la ligne visée existe (un 404 toléré par
    // `absent` n'est pas une erreur)
    async Task<(bool Found, JsonDocument? Json)> SendAsync(HttpRequestMessage request, bool absent = false)
    {
        using var response = await http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        var found = response.StatusCode != HttpStatusCode.NotFound;
        if (!response.IsSuccessStatusCode && !(absent && !found)) throw new RejectedException(Message(text, response));
        return (found, text.Length > 0 ? JsonDocument.Parse(text) : null);
    }

    // Lecture et ajout : la réponse seule
    async Task<JsonDocument?> Json(HttpRequestMessage request) => (await SendAsync(request)).Json;

    // Lecture synchrone (interfaces de Power Fx) d'une page de `size` lignes au plus : réponse JSON ; erreur du serveur :
    // HttpRequestException
    JsonDocument Get(string path, int size)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Prefer", $"odata.maxpagesize={size}");
        using var response = http.Send(request);
        using var reader = new StreamReader(response.Content.ReadAsStream());
        var text = reader.ReadToEnd();
        if (!response.IsSuccessStatusCode) throw new HttpRequestException($"{source.Name} : {Message(text, response)}");
        return JsonDocument.Parse(text);
    }

    // Message d'une réponse en erreur : error.message de la Web API, sinon le statut (corps vide ou non JSON : passerelle, proxy)
    static string Message(string text, HttpResponseMessage response) =>
        Connections.Message(text) ?? $"{(int)response.StatusCode} {response.ReasonPhrase}";

    Column Column(string name) => source.Columns!.First(c => c.Name == name);

    static string Navigation(Column lookup) => lookup.Navigation ?? lookup.Name;

    // ---- Lecture ----

    Dictionary<string, object> Row(JsonElement row)
    {
        var result = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var (column, attribute) in _columns)
            if (row.TryGetProperty(attribute, out var value) && value.ValueKind != JsonValueKind.Null && Value(column, value) is { } v)
                result[column.Name] = v;
        return result;
    }

    object? Value(Column column, JsonElement value) => column.Type switch
    {
        ColumnType.Text => value.GetString(),
        ColumnType.Number => value.GetDouble(),
        ColumnType.Boolean => value.GetBoolean(),
        ColumnType.Guid or ColumnType.Lookup => value.GetGuid(),
        ColumnType.Date => DateTime.ParseExact(value.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture),
        ColumnType.DateTime => value.GetDateTime(),
        // Oui/Non : valeur booléenne, libellés sous « 1 » et « 0 »
        ColumnType.Choice => Label(column, value.ValueKind switch
        {
            JsonValueKind.True => "1",
            JsonValueKind.False => "0",
            _ => value.GetInt32().ToString(CultureInfo.InvariantCulture),
        }),
        ColumnType.Choices => value.GetString()!.Split(',').Select(v => Label(column, v)).OfType<string>().ToList(),
        ColumnType.Image => new SourceImage(value.ToString()),
        // Jamais lues (Stored)
        ColumnType.File or ColumnType.Untyped or ColumnType.Relation or ColumnType.ManyToMany or ColumnType.Record or ColumnType.Table
            or ColumnType.Attachments => null,
    };

    IReadOnlyDictionary<string, string> Labels(Column column) =>
        column.OptionSet != null && data.OptionValues.TryGetValue(column.OptionSet, out var labels) ? labels : new Dictionary<string, string>();

    string? Label(Column column, string value) => Labels(column).GetValueOrDefault(value);

    // ---- Écriture ----

    JsonContent Body(IEnumerable<KeyValuePair<string, object?>> values)
    {
        var body = new JsonObject();
        foreach (var (name, value) in values)
        {
            var column = Column(name);
            if (column.Type == ColumnType.Lookup && value == null) body[Attribute(name)] = null;
            else if (column.Type == ColumnType.Lookup) body[$"{Navigation(column)}@odata.bind"] = $"/{Target(column)}({value})";
            else body[name] = Json(column, value);
        }
        return JsonContent.Create(body);
    }

    JsonNode? Json(Column column, object? value) => (column.Type, value) switch
    {
        (_, null) => null,
        (ColumnType.Date, DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        // Date et heure sans fuseau : heure locale, comme la saisie dans Power Apps
        (ColumnType.DateTime, DateTime d) => d.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
        (ColumnType.Choice, string label) when column.OptionSet != null && data.BooleanOptionSets.Contains(column.OptionSet) => Value(column, label) == "1",
        (ColumnType.Choice, string label) => int.Parse(Value(column, label), CultureInfo.InvariantCulture),
        (ColumnType.Choices, IEnumerable<string> labels) => string.Join(",", labels.Select(l => Value(column, l))),
        (_, string s) => s,
        (_, double n) => n,
        (_, bool b) => b,
        (_, Guid g) => g.ToString(),
        _ => throw new InvalidOperationException(T($"{column.Name} : valeur non enregistrable ({value.GetType().Name})")),
    };

    // Valeur Dataverse d'un libellé de choix
    string Value(Column column, string label) =>
        Labels(column).FirstOrDefault(l => l.Value == label).Key ?? throw new RejectedException(T($"{column.Display ?? column.Name} : choix inconnu ({label})"));

    string Target(Column lookup) =>
        data.Sources.FirstOrDefault(s => lookup.Targets is [var t] && string.Equals(s.LogicalName, t, StringComparison.OrdinalIgnoreCase))?.EntitySet
        ?? throw new RejectedException(T($"{lookup.Display ?? lookup.Name} : table visée absente de l'app"));
}
