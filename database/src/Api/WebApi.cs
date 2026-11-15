// Web API Dataverse (/api/data/v9.2/), sans authentification : jeu d'entités (GET avec $select, $filter, $orderby, $top, $expand,
// $apply ; POST), ligne <set>(<id>) (GET, PATCH, DELETE), lignes liées <set>(<id>)/<navigation> (GET : 1-N, N-N), lookup
// <set>(<id>)/<navigation>/$ref (PUT, DELETE), association N-N (POST …/<navigation>/$ref, DELETE …/<navigation>(<id>)/$ref),
// métadonnées (Api/Definitions), WhoAmI, RetrieveCurrentOrganization, solutions, organisation et langues (Api/Platform).
// Erreurs : { "error": { "code", "message" } }, comme Dataverse.
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Dataworld.OData;
using Dataworld.Schema;
using Dataworld.Storage;

namespace Dataworld.Api;

static partial class WebApi
{
    public const string Root = "/api/data/v9.2/";

    [GeneratedRegex(@"^(?<set>[A-Za-z_]\w*)(?:\((?<key>[^)]*)\))?(?:/(?<nav>[A-Za-z_]\w*)(?:\((?<related>[^)]*)\))?(?<ref>/\$ref)?)?$")]
    private static partial Regex Resource();

    public static void Map(WebApplication app, Database db)
    {
        var writes = new Writes(db, Platform.User);
        app.Map(Root + "{**path}", async (HttpContext http, string? path) =>
        {
            try
            {
                JsonObject? body = null;
                if (http.Request.ContentLength > 0 || http.Request.Headers.TransferEncoding.Count > 0)
                    body = await JsonNode.ParseAsync(http.Request.Body) as JsonObject ?? throw ODataException.BadRequest("JSON object expected.");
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
            catch (JsonException e)
            {
                await Error(http, ODataException.BadRequest($"Invalid JSON: {e.Message}"));
            }
            // Littéral illisible de la requête ou du corps (date, nombre, GUID)
            catch (Exception e) when (e is FormatException or OverflowException)
            {
                await Error(http, ODataException.BadRequest($"Invalid value: {e.Message}"));
            }
            // Panne du service : même format d'erreur, et la trace en console
            catch (Exception e) when (!http.Response.HasStarted)
            {
                Console.Error.WriteLine(e);
                await Error(http, new ODataException(500, "0x80040216", $"An unexpected error occurred: {e.Message}"));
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
        if (method == "GET" && Platform.Get(db, path, request.Query, url) is { } platform) return Response.Ok(platform);

        if (Definitions.Matches(path))
            return method == "GET" ? Response.Ok(Definitions.Get(db, path, request.Query, url))
                : throw new ODataException(405, "0x80060888", "Dataworld metadata is read-only: the schema comes from the .msapr of the apps.");

        var match = Resource().Match(path);
        if (!match.Success) throw new ODataException(404, "0x80060888", $"Resource not found for the segment '{path.Split('/')[0]}'.");
        var table = db.TableBySet(match.Groups["set"].Value)
            ?? throw new ODataException(404, "0x80060888", $"Resource not found for the segment '{match.Groups["set"].Value}'.");
        var id = Key(match.Groups["key"]);
        var query = request.Query;
        foreach (var option in query.Keys.Where(k => k.StartsWith('$') && k is not ("$select" or "$filter" or "$orderby" or "$top" or "$skiptoken" or "$apply" or "$expand")))
            throw ODataException.BadRequest($"The query option '{option}' is not supported by Dataworld.");
        var prefer = request.Headers["Prefer"].SelectMany(p => (p ?? "").Split(',', StringSplitOptions.TrimEntries)).ToList();
        var representation = prefer.Contains("return=representation");
        var formatted = prefer.Any(p => p.StartsWith("odata.include-annotations=", StringComparison.Ordinal) && (p.Contains("FormattedValue") || p.Contains('*')));
        var top = query["$top"].Count > 0 ? int.TryParse(query["$top"], out var t) && t >= 0 ? t : throw ODataException.BadRequest("$top: integer expected.") : (int?)null;
        var read = new Query.Read(query["$select"], query["$filter"], query["$orderby"], top, query["$expand"], formatted);

        // Page de lignes ; page suivante : même requête, position dans $skiptoken (lien relatif à la racine du service)
        Response Page(Table rows, Query.Scope? scope = null)
        {
            var skip = int.TryParse(query["$skiptoken"], out var s) ? s : 0;
            var pageSize = prefer.Select(p => p.StartsWith("odata.maxpagesize=", StringComparison.Ordinal) && int.TryParse(p["odata.maxpagesize=".Length..], out var n) ? n : 0)
                .FirstOrDefault(n => n > 0, Query.PageSize);
            var (list, next) = Query.Rows(db, rows, read, skip, Math.Min(pageSize, Query.PageSize), scope);
            var result = new JsonObject { ["@odata.context"] = $"{url}$metadata#{rows.EntitySet}", ["value"] = new JsonArray([.. list]) };
            if (next != null)
                result["@odata.nextLink"] = $"{path}{QueryString.Create(query.Where(q => q.Key != "$skiptoken").Append(new("$skiptoken", next.ToString())))}";
            return Response.Ok(result);
        }

        if (match.Groups["nav"].Success)
        {
            var navigation = match.Groups["nav"].Value;
            var key = id ?? throw ODataException.BadRequest("Key expected before a navigation property.");
            var related = Key(match.Groups["related"]);
            var many = db.ManyToManyBy(table, navigation);
            if (match.Groups["ref"].Success)
            {
                switch (method)
                {
                    case "DELETE" when many != null:
                        writes.Dissociate(table, key, many, related ?? throw ODataException.BadRequest($"{navigation}: key of the associated row expected."));
                        return Response.NoContent;
                    case "DELETE" when related == null:
                        writes.Link(table, key, navigation, null);
                        return Response.NoContent;
                    case "POST" when many != null && related == null:
                        writes.Associate(table, key, many, Reference(body));
                        return Response.NoContent;
                    case "PUT" when many == null && related == null:
                        writes.Link(table, key, navigation, Reference(body));
                        return Response.NoContent;
                }
                throw new ODataException(405, "0x80060888", $"{method} is not supported on '{path}'.");
            }
            if (method != "GET" || related != null) throw new ODataException(405, "0x80060888", $"{method} is not supported on '{path}'.");
            if (!writes.Exists(table, key)) throw ODataException.NotFound(table.LogicalName, key);
            // N-N : lignes de l'autre table associées ; 1-N : lignes dont le lookup vise celle-ci
            if (many != null)
            {
                var other = db.Table(many.Other)!;
                return Page(other, new Query.Scope($"{Database.Quote(other.PrimaryId)} IN (SELECT {Database.Quote(many.OtherAttribute)} "
                    + $"FROM {Database.Quote(many.Relationship.Intersect)} WHERE {Database.Quote(many.Attribute)} = $scope)", key));
            }
            foreach (var child in db.Tables)
                if (child.Lookups.FirstOrDefault(l => l.Target == table.LogicalName && l.ReferencedNavigation == navigation) is { } lookup)
                    return Page(child, new Query.Scope($"{Database.Quote(lookup.Attribute)} = $scope", key));
            throw ODataException.BadRequest($"'{navigation}' is not a collection-valued navigation property of '{table.ODataType}' supported by Dataworld.");
        }

        switch (method, id)
        {
            case ("GET", null) when query["$apply"].Count > 0:
                return Response.Ok(Query.Aggregate(db, table, query["$apply"]!));
            case ("GET", null):
                return Page(table);
            case ("GET", Guid key):
                var row = Query.Row(db, table, key, read) ?? throw ODataException.NotFound(table.LogicalName, key);
                row.Insert(0, "@odata.context", $"{url}$metadata#{table.EntitySet}/$entity");
                return Response.Ok(row);
            case ("POST", null):
                var created = writes.Create(table, body ?? throw ODataException.BadRequest("Request body expected."));
                return Written(table, created, url, read, representation, 201, db);
            case ("PATCH", Guid key):
                writes.Update(table, key, body ?? throw ODataException.BadRequest("Request body expected."),
                    request.Headers.IfMatch.FirstOrDefault(), request.Headers.IfNoneMatch.FirstOrDefault(),
                    string.Equals(request.Headers["AutoDisassociate"].FirstOrDefault(), "true", StringComparison.OrdinalIgnoreCase));
                return Written(table, key, url, read, representation, 200, db);
            case ("DELETE", Guid key):
                writes.Delete(table, key);
                return Response.NoContent;
        }
        throw new ODataException(405, "0x80060888", $"{method} is not supported on '{path}'.");
    }

    // Clé entre parenthèses : GUID (clé alternative refusée) ; null sans clé
    static Guid? Key(Group group)
    {
        if (!group.Success) return null;
        return Guid.TryParse(group.Value, out var key) ? key : throw ODataException.BadRequest($"Alternate keys are not supported by Dataworld ({group.Value}).");
    }

    static string Reference(JsonObject? body) => Metadata.Str(body?["@odata.id"]) ?? throw ODataException.BadRequest("@odata.id expected.");

    // Réponse d'une écriture : ligne enregistrée (Prefer: return=representation), sinon 204 et son adresse (OData-EntityId)
    static Response Written(Table table, Guid id, string url, Query.Read read, bool representation, int status, Database db)
    {
        var headers = new Dictionary<string, string> { ["OData-EntityId"] = $"{url}{table.EntitySet}({id})" };
        if (!representation) return new Response(204, null, headers);
        headers["Preference-Applied"] = "return=representation";
        var row = Query.Row(db, table, id, read)!;
        row.Insert(0, "@odata.context", $"{url}$metadata#{table.EntitySet}/$entity");
        return new Response(status, row, headers);
    }
}
