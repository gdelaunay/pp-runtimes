// Web API Dataverse (/api/data/v9.2/), sans authentification : jeu d'entités (GET avec $select, $filter, $orderby, $top, $apply ;
// POST), ligne <set>(<id>) (GET, PATCH, DELETE), lookup <set>(<id>)/<navigation>/$ref (PUT, DELETE), WhoAmI,
// RetrieveCurrentOrganization. Erreurs : { "error": { "code", "message" } }, comme Dataverse.
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DataWorld.OData;
using DataWorld.Schema;
using DataWorld.Storage;

namespace DataWorld.Api;

static partial class WebApi
{
    public const string Root = "/api/data/v9.2/";

    // Identité du service : utilisateur (propriétaire des lignes), organisation, environnement
    public static readonly Guid User = new("d0d0d0d0-0000-4000-8000-000000000001");
    static readonly Guid Organization = new("d0d0d0d0-0000-4000-8000-000000000002");
    static readonly Guid BusinessUnit = new("d0d0d0d0-0000-4000-8000-000000000003");

    [GeneratedRegex(@"^(?<set>[A-Za-z_]\w*)(?:\((?<key>[^)]*)\))?(?:/(?<nav>[A-Za-z_]\w*)/\$ref)?$")]
    private static partial Regex Resource();

    public static void Map(WebApplication app, Database db)
    {
        var writes = new Writes(db, User);
        app.Map(Root + "{**path}", async (HttpContext http, string? path) =>
        {
            JsonObject? body = null;
            try
            {
                if (http.Request.ContentLength > 0 || http.Request.Headers.TransferEncoding.Count > 0)
                    body = await JsonNode.ParseAsync(http.Request.Body) as JsonObject ?? throw ODataException.BadRequest("JSON object expected.");
            }
            catch (JsonException e)
            {
                await Error(http, ODataException.BadRequest($"Invalid JSON: {e.Message}"));
                return;
            }
            try
            {
                var (status, json, headers) = await db.Locked(() => Handle(http.Request, path ?? "", body, db, writes));
                http.Response.StatusCode = status;
                http.Response.Headers["OData-Version"] = "4.0";
                foreach (var (name, value) in headers) http.Response.Headers[name] = value;
                if (json != null)
                {
                    http.Response.ContentType = "application/json; odata.metadata=minimal";
                    await http.Response.WriteAsync(json.ToJsonString());
                }
            }
            catch (ODataException e)
            {
                await Error(http, e);
            }
        });
    }

    static async Task Error(HttpContext http, ODataException e)
    {
        http.Response.StatusCode = e.Status;
        http.Response.ContentType = "application/json";
        await http.Response.WriteAsync(new JsonObject { ["error"] = new JsonObject { ["code"] = e.Code, ["message"] = e.Message } }.ToJsonString());
    }

    sealed record Response(int Status, JsonObject? Json, Dictionary<string, string> Headers)
    {
        public static Response Ok(JsonObject json) => new(200, json, []);
        public static Response NoContent => new(204, null, []);
    }

    static Response Handle(HttpRequest request, string path, JsonObject? body, Database db, Writes writes)
    {
        var url = $"{request.Scheme}://{request.Host}{Root}";
        var method = request.Method;
        if (path is "" && method == "GET")
            return Response.Ok(new JsonObject
            {
                ["@odata.context"] = $"{url}$metadata",
                ["value"] = new JsonArray([.. db.Tables.Select(t => new JsonObject { ["name"] = t.EntitySet, ["kind"] = "EntitySet", ["url"] = t.EntitySet })]),
            });
        if (path is "WhoAmI" or "WhoAmI()" && method == "GET")
            return Response.Ok(new JsonObject
            {
                ["@odata.context"] = $"{url}$metadata#Microsoft.Dynamics.CRM.WhoAmIResponse",
                ["BusinessUnitId"] = BusinessUnit.ToString(), ["UserId"] = User.ToString(), ["OrganizationId"] = Organization.ToString(),
            });
        if (path.StartsWith("RetrieveCurrentOrganization", StringComparison.Ordinal) && method == "GET")
            return Response.Ok(new JsonObject
            {
                ["Detail"] = new JsonObject
                {
                    ["OrganizationId"] = Organization.ToString(), ["FriendlyName"] = "DataWorld", ["UniqueName"] = "dataworld", ["UrlName"] = "dataworld",
                    ["EnvironmentId"] = Organization.ToString(), ["OrganizationVersion"] = "9.2", ["State"] = "Enabled",
                },
            });

        var match = Resource().Match(path);
        if (!match.Success) throw new ODataException(404, "0x80060888", $"Resource not found for the segment '{path.Split('/')[0]}'.");
        var table = db.TableBySet(match.Groups["set"].Value)
            ?? throw new ODataException(404, "0x80060888", $"Resource not found for the segment '{match.Groups["set"].Value}'.");
        Guid? id = null;
        if (match.Groups["key"].Success)
        {
            if (!Guid.TryParse(match.Groups["key"].Value, out var key))
                throw ODataException.BadRequest($"Alternate keys are not supported by DataWorld ({match.Groups["key"].Value}).");
            id = key;
        }
        var query = request.Query;
        foreach (var option in query.Keys.Where(k => k.StartsWith('$') && k is not ("$select" or "$filter" or "$orderby" or "$top" or "$skiptoken" or "$apply")))
            throw ODataException.BadRequest($"The query option '{option}' is not supported by DataWorld.");
        var prefer = request.Headers["Prefer"].SelectMany(p => (p ?? "").Split(',', StringSplitOptions.TrimEntries)).ToList();
        var representation = prefer.Contains("return=representation");
        string? select = query["$select"];

        if (match.Groups["nav"].Success)
            switch (method)
            {
                case "DELETE":
                    writes.Link(table, id ?? throw ODataException.BadRequest("Key expected."), match.Groups["nav"].Value, null);
                    return Response.NoContent;
                case "PUT":
                    var reference = Metadata.Str(body?["@odata.id"]) ?? throw ODataException.BadRequest("@odata.id expected.");
                    writes.Link(table, id ?? throw ODataException.BadRequest("Key expected."), match.Groups["nav"].Value, reference);
                    return Response.NoContent;
                default:
                    throw new ODataException(405, "0x80060888", $"{method} is not supported on $ref.");
            }

        switch (method, id)
        {
            case ("GET", null) when query["$apply"].Count > 0:
                return Response.Ok(Query.Aggregate(db, table, query["$apply"]!));
            case ("GET", null):
                var top = query["$top"].Count > 0 ? int.TryParse(query["$top"], out var t) && t >= 0 ? t : throw ODataException.BadRequest("$top: integer expected.") : (int?)null;
                var skip = int.TryParse(query["$skiptoken"], out var s) ? s : 0;
                var pageSize = prefer.Select(p => p.StartsWith("odata.maxpagesize=", StringComparison.Ordinal) && int.TryParse(p["odata.maxpagesize=".Length..], out var n) ? n : 0)
                    .FirstOrDefault(n => n > 0, Query.PageSize);
                var (rows, next) = Query.Rows(db, table, select, query["$filter"], query["$orderby"], top, skip, Math.Min(pageSize, Query.PageSize));
                var list = new JsonObject { ["@odata.context"] = $"{url}$metadata#{table.EntitySet}", ["value"] = new JsonArray([.. rows]) };
                if (next != null)
                    list["@odata.nextLink"] = $"{url}{table.EntitySet}{QueryString.Create(query.Where(q => q.Key != "$skiptoken").Append(new("$skiptoken", next.ToString())))}";
                return Response.Ok(list);
            case ("GET", Guid key):
                var row = Query.Row(db, table, key, select) ?? throw ODataException.NotFound(table.LogicalName, key);
                row.Insert(0, "@odata.context", $"{url}$metadata#{table.EntitySet}/$entity");
                return Response.Ok(row);
            case ("POST", null):
                var created = writes.Create(table, body ?? throw ODataException.BadRequest("Request body expected."));
                return Written(table, created, url, select, representation, 201, db);
            case ("PATCH", Guid key):
                writes.Update(table, key, body ?? throw ODataException.BadRequest("Request body expected."), request.Headers.IfMatch.FirstOrDefault());
                return Written(table, key, url, select, representation, 200, db);
            case ("DELETE", Guid key):
                writes.Delete(table, key);
                return Response.NoContent;
        }
        throw new ODataException(405, "0x80060888", $"{method} is not supported on '{path}'.");
    }

    // Réponse d'une écriture : ligne enregistrée (Prefer: return=representation), sinon 204 et son adresse (OData-EntityId)
    static Response Written(Table table, Guid id, string url, string? select, bool representation, int status, Database db)
    {
        var headers = new Dictionary<string, string> { ["OData-EntityId"] = $"{url}{table.EntitySet}({id})" };
        if (!representation) return new Response(204, null, headers);
        headers["Preference-Applied"] = "return=representation";
        var row = Query.Row(db, table, id, select)!;
        row.Insert(0, "@odata.context", $"{url}$metadata#{table.EntitySet}/$entity");
        return new Response(status, row, headers);
    }
}
