// EntityDefinitions : métadonnées des tables, telles que gardées (EntityMetadata du .msapr), comme la Web API.
// EntityDefinitions[(LogicalName='x') | (<MetadataId>)][/<collection>[(LogicalName='y') | (<MetadataId>)][/<type>]] :
// $select, $filter (propriétés simples), $expand (Attributes, Keys, relations ; OptionSet, GlobalOptionSet d'une colonne), avec
// options imbriquées ($select, $expand, $filter) ; conversion vers un type de colonne (Microsoft.Dynamics.CRM.<Type>AttributeMetadata).
// Propriétés de navigation absentes des métadonnées (Keys) : collection vide.
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DataWorld.OData;
using DataWorld.Storage;
using static DataWorld.Schema.Metadata;

namespace DataWorld.Api;

static partial class Definitions
{
    static readonly HashSet<string> Collections = ["Attributes", "Keys", "ManyToOneRelationships", "OneToManyRelationships", "ManyToManyRelationships"];
    // Navigations : collections des métadonnées, choix d'une colonne, éditeur d'une solution (Api/Platform)
    static readonly HashSet<string> Navigations = [.. Collections, "OptionSet", "GlobalOptionSet", "publisherid"];

    [GeneratedRegex(@"^EntityDefinitions(?:\((?<key>[^)]*)\))?(?:/(?<collection>\w+)(?:\((?<item>[^)]*)\))?(?:/(?<cast>[\w.]+))?)?$")]
    private static partial Regex Path();

    [GeneratedRegex(@"^(?:\w+=)?'(?<name>[^']*)'$|^(?<id>[0-9a-fA-F-]{36})$")]
    private static partial Regex Key();

    public static bool Matches(string path) => path == "EntityDefinitions" || path.StartsWith("EntityDefinitions(", StringComparison.Ordinal)
        || path.StartsWith("EntityDefinitions/", StringComparison.Ordinal);

    public static JsonObject Get(Database db, string path, IQueryCollection query, string url)
    {
        var match = Path().Match(path);
        if (!match.Success) throw NotFound(path);
        var (select, filter, expand) = ((string?)query["$select"], (string?)query["$filter"], (string?)query["$expand"]);
        var tables = db.Tables.Select(t => db.Metadata(t.LogicalName)!).ToList();
        if (!match.Groups["key"].Success)
        {
            if (match.Groups["collection"].Success) throw NotFound(path);
            return List($"{url}$metadata#EntityDefinitions", tables, select, filter, expand);
        }
        var table = Find(tables, match.Groups["key"].Value, "LogicalName") ?? throw NotFound(path);
        if (!match.Groups["collection"].Success)
            return Single($"{url}$metadata#EntityDefinitions/$entity", Shape(table, select, expand));

        var collection = match.Groups["collection"].Value;
        if (!Collections.Contains(collection)) throw NotFound(path);
        var items = Array(table[collection]).OfType<JsonObject>();
        if (match.Groups["cast"].Success)
        {
            var type = $"#{match.Groups["cast"].Value}";
            items = items.Where(i => Str(i["@odata.type"]) == type);
        }
        var context = $"{url}$metadata#EntityDefinitions('{Str(table["LogicalName"])}')/{collection}";
        if (!match.Groups["item"].Success) return List(context, [.. items], select, filter, expand);
        var item = Find([.. items], match.Groups["item"].Value, collection == "Attributes" ? "LogicalName" : "SchemaName") ?? throw NotFound(path);
        return Single($"{context}/$entity", Shape(item, select, expand));
    }

    // Collection de JSON : éléments retenus par $filter, mis en forme par $select et $expand
    internal static JsonObject List(string context, List<JsonObject> items, string? select, string? filter, string? expand)
    {
        var condition = string.IsNullOrWhiteSpace(filter) ? null : Filter.Parse(filter);
        return new JsonObject
        {
            ["@odata.context"] = context,
            ["value"] = new JsonArray([.. items.Where(i => condition == null || Test(condition, i)).Select(i => Shape(i, select, expand))]),
        };
    }

    static JsonObject Single(string context, JsonObject item)
    {
        item.Insert(0, "@odata.context", context);
        return item;
    }

    // Élément par sa clé : 'nom', LogicalName='nom' (ou SchemaName pour une relation), ou MetadataId
    static JsonObject? Find(List<JsonObject> items, string key, string nameProperty)
    {
        var match = Key().Match(key);
        if (!match.Success) return null;
        return match.Groups["name"].Success
            ? items.FirstOrDefault(i => string.Equals(Str(i[nameProperty]), match.Groups["name"].Value, StringComparison.OrdinalIgnoreCase))
            : items.FirstOrDefault(i => Guid.TryParse(Str(i["MetadataId"]), out var id) && id == Guid.Parse(match.Groups["id"].Value));
    }

    // Propriétés demandées ($select ; toutes sans $select, hors navigations) et navigations développées ($expand)
    static JsonObject Shape(JsonObject source, string? select, string? expand)
    {
        var result = new JsonObject();
        if (source["@odata.type"] is { } type) result["@odata.type"] = type.DeepClone();
        var selected = string.IsNullOrWhiteSpace(select) ? null
            : select.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        foreach (var (name, value) in source)
            if (!name.StartsWith('@') && !Navigations.Contains(name) && (selected == null || selected.Contains(name) || name == "MetadataId"))
                result[name] = value?.DeepClone();
        foreach (var item in Query.Split(expand ?? ""))
        {
            var open = item.IndexOf('(');
            var name = open < 0 ? item : item[..open].Trim();
            if (!Navigations.Contains(name)) throw ODataException.BadRequest($"Could not find a property named '{name}' to expand.");
            var options = Options(open < 0 ? "" : item[(open + 1)..^1]);
            var (nestedSelect, nestedFilter, nestedExpand) = (options.GetValueOrDefault("$select"), options.GetValueOrDefault("$filter"), options.GetValueOrDefault("$expand"));
            result[name] = Collections.Contains(name)
                ? List("", [.. Array(source[name]).OfType<JsonObject>()], nestedSelect, nestedFilter, nestedExpand)["value"]!.DeepClone()
                : source[name] is JsonObject o ? Shape(o, nestedSelect, nestedExpand) : null;
        }
        return result;
    }

    // Options imbriquées d'un $expand, séparées par des points-virgules
    static Dictionary<string, string> Options(string text)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        var (depth, start) = (0, 0);
        for (var i = 0; i <= text.Length; i++)
        {
            if (i < text.Length && text[i] == '(') depth++;
            else if (i < text.Length && text[i] == ')') depth--;
            else if (i == text.Length || text[i] == ';' && depth == 0)
            {
                var option = text[start..i].Trim();
                start = i + 1;
                if (option.Length == 0) continue;
                var equal = option.IndexOf('=');
                if (equal < 0 || option[..equal] is not ("$select" or "$filter" or "$expand"))
                    throw ODataException.BadRequest($"$expand: unsupported option '{option}'.");
                options[option[..equal]] = option[(equal + 1)..];
            }
        }
        return options;
    }

    // Filtre sur les propriétés simples d'un élément (textes sans casse)
    static bool Test(FilterNode node, JsonObject item) => node switch
    {
        And and => Test(and.Left, item) && Test(and.Right, item),
        Or or => Test(or.Left, item) || Test(or.Right, item),
        Not not => !Test(not.Operand, item),
        Call call => Str(item[call.Property]) is { } text && call.Value.Value is string part && call.Function switch
        {
            "startswith" => text.StartsWith(part, StringComparison.OrdinalIgnoreCase),
            "endswith" => text.EndsWith(part, StringComparison.OrdinalIgnoreCase),
            _ => text.Contains(part, StringComparison.OrdinalIgnoreCase),
        },
        Comparison c => Compare(item[c.Property], c.Value) is { } order && c.Op switch
        {
            "eq" => order == 0,
            "ne" => order != 0,
            "lt" => order < 0,
            "le" => order <= 0,
            "gt" => order > 0,
            _ => order >= 0,
        },
        _ => false,
    };

    static int? Compare(JsonNode? value, Literal literal) => (value?.GetValueKind(), literal.Value) switch
    {
        (null or JsonValueKind.Null, null) => 0,
        (null or JsonValueKind.Null, _) or (_, null) => 1,
        (JsonValueKind.String, string s) => string.Compare(value!.GetValue<string>(), s, StringComparison.OrdinalIgnoreCase),
        (JsonValueKind.String, Guid g) when Guid.TryParse(value!.GetValue<string>(), out var id) => id.CompareTo(g),
        (JsonValueKind.Number, double n) => value!.GetValue<double>().CompareTo(n),
        (JsonValueKind.True or JsonValueKind.False, bool b) => value!.GetValue<bool>().CompareTo(b),
        _ => null,
    };

    static ODataException NotFound(string path) => new(404, "0x80060888", $"Resource not found for the segment '{path}'.");
}
