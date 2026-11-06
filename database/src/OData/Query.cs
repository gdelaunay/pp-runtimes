// Lecture d'une table, comme Dataverse : $select, $filter, $orderby, $top, pages (Prefer: odata.maxpagesize, @odata.nextLink) ;
// agrégats par $apply=[filter(…)/]aggregate(…). Sémantique relevée en direct (DataverseTests du runtime canvas) : textes
// comparés sans casse ni accents ; colonne vide différente de toute valeur (ne vrai), ni inférieure ni supérieure, triée avant
// les valeurs (après en ordre décroissant) ; agrégat refusé au-delà de MaxAggregateRows lignes.
using System.Globalization;
using System.Text.Json.Nodes;
using DataWorld.Api;
using DataWorld.Schema;
using DataWorld.Storage;
using Microsoft.Data.Sqlite;
using static DataWorld.Storage.Database;

namespace DataWorld.OData;

static class Query
{
    public const int PageSize = 5000;
    public const int MaxAggregateRows = 50000;

    sealed class Parameters
    {
        public readonly List<(string, object?)> List = [];

        public string Add(object? value)
        {
            var name = $"$p{List.Count}";
            List.Add((name, value));
            return name;
        }
    }

    // Colonnes de $select (toutes sans $select), clé primaire comprise
    public static List<Schema.Attribute> Select(Table table, string? select)
    {
        if (string.IsNullOrWhiteSpace(select)) return [.. table.Attributes];
        var columns = select.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(n => Property(table, n)).ToList();
        if (!columns.Any(c => c.LogicalName == table.PrimaryId)) columns.Insert(0, table.Attribute(table.PrimaryId)!);
        return [.. columns.Distinct()];
    }

    static Schema.Attribute Property(Table table, string name) => table.ByODataName(name)
        ?? throw ODataException.BadRequest($"Could not find a property named '{name}' on type '{table.ODataType}'.");

    // Lignes d'une page ; next : position de la page suivante (null : dernière page)
    public static (List<JsonObject> Rows, int? Next) Rows(Database db, Table table, string? select, string? filter, string? orderby, int? top, int skip, int pageSize)
    {
        var columns = Select(table, select);
        var parameters = new Parameters();
        var limit = top ?? pageSize + 1;
        var sql = $"SELECT {string.Join(", ", columns.Select(c => Quote(c.LogicalName)))} FROM {Quote(table.LogicalName)}"
            + Where(table, filter, parameters) + OrderBy(table, orderby) + $" LIMIT {limit} OFFSET {skip}";
        using var command = db.Command(sql, [.. parameters.List]);
        using var reader = command.ExecuteReader();
        var rows = new List<JsonObject>();
        while (reader.Read()) rows.Add(Row(table, columns, reader));
        if (top != null || rows.Count <= pageSize) return (rows, null);
        rows.RemoveAt(rows.Count - 1);
        return (rows, skip + pageSize);
    }

    // Ligne d'après sa clé ; null si absente
    public static JsonObject? Row(Database db, Table table, Guid id, string? select)
    {
        var columns = Select(table, select);
        using var command = db.Command($"SELECT {string.Join(", ", columns.Select(c => Quote(c.LogicalName)))} FROM {Quote(table.LogicalName)} WHERE {Quote(table.PrimaryId)} = $id",
            ("$id", Values.Guid(id)));
        using var reader = command.ExecuteReader();
        return reader.Read() ? Row(table, columns, reader) : null;
    }

    static JsonObject Row(Table table, List<Schema.Attribute> columns, SqliteDataReader reader)
    {
        var row = new JsonObject();
        for (var i = 0; i < columns.Count; i++)
        {
            var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
            if (columns[i].LogicalName == "versionnumber" && value != null) row["@odata.etag"] = $"W/\"{value}\"";
            row[columns[i].ODataName] = Values.ToJson(columns[i], value);
        }
        return row;
    }

    static string Where(Table table, string? filter, Parameters parameters) =>
        string.IsNullOrWhiteSpace(filter) ? "" : $" WHERE {Sql(table, Filter.Parse(filter), parameters)}";

    static string Sql(Table table, FilterNode node, Parameters parameters)
    {
        switch (node)
        {
            case And and:
                return $"({Sql(table, and.Left, parameters)} AND {Sql(table, and.Right, parameters)})";
            case Or or:
                return $"({Sql(table, or.Left, parameters)} OR {Sql(table, or.Right, parameters)})";
            case Not not:
                return $"(NOT {Sql(table, not.Operand, parameters)})";
            case Call call:
                var a = Property(table, call.Property);
                if (a.Kind != Kind.Text || call.Value.Kind != LiteralKind.String)
                    throw ODataException.BadRequest($"{call.Function}: text property and text value expected ({call.Property}).");
                return $"dv_{call.Function}({Quote(a.LogicalName)}, {parameters.Add(call.Value.Value)})";
            case Comparison c:
                var column = Property(table, c.Property);
                var name = Quote(column.LogicalName);
                if (c.Value.Kind == LiteralKind.Null)
                    return c.Op switch { "eq" => $"{name} IS NULL", "ne" => $"{name} IS NOT NULL", _ => "0" };
                var value = parameters.Add(Values.Literal(table, column, c.Value));
                if (column.Kind == Kind.Text) value += $" COLLATE {Collation}";
                var op = c.Op switch { "eq" => "=", "ne" => "<>", "lt" => "<", "le" => "<=", "gt" => ">", _ => ">=" };
                // Colonne vide : comparaison fausse, sauf ne
                return $"coalesce({name} {op} {value}, {(c.Op == "ne" ? 1 : 0)})";
        }
        throw new InvalidOperationException(node.ToString());
    }

    // Tri demandé, puis clé primaire (ordre stable entre les pages)
    static string OrderBy(Table table, string? orderby)
    {
        var terms = new List<string>();
        foreach (var term in (orderby ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = term.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 2 || parts.Length == 2 && parts[1] is not ("asc" or "desc"))
                throw ODataException.BadRequest($"Syntax error in $orderby: '{term}'.");
            var column = Property(table, parts[0]);
            terms.Add($"{Quote(column.LogicalName)}{(column.Kind == Kind.Text ? $" COLLATE {Collation}" : "")}{(parts is [_, "desc"] ? " DESC" : "")}");
        }
        terms.Add(Quote(table.PrimaryId));
        return $" ORDER BY {string.Join(", ", terms)}";
    }

    // $apply=[filter(<filtre>)/]aggregate(<colonne> with sum|average|min|max|countdistinct as <alias>, $count as <alias>…)
    public static JsonObject Aggregate(Database db, Table table, string apply)
    {
        string? filter = null;
        var rest = apply.Trim();
        if (rest.StartsWith("filter(", StringComparison.Ordinal))
        {
            var end = Closing(rest, "filter".Length);
            filter = rest["filter(".Length..end];
            rest = rest[(end + 1)..].TrimStart();
            if (!rest.StartsWith('/')) throw ODataException.BadRequest($"$apply: '/' expected after filter(...).");
            rest = rest[1..].TrimStart();
        }
        if (!rest.StartsWith("aggregate(", StringComparison.Ordinal) || Closing(rest, "aggregate".Length) != rest.Length - 1)
            throw ODataException.BadRequest($"$apply: only [filter(...)/]aggregate(...) is supported ({apply}).");
        var items = rest["aggregate(".Length..^1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        var parameters = new Parameters();
        var where = Where(table, filter, parameters);
        using (var count = db.Command($"SELECT COUNT(*) FROM {Quote(table.LogicalName)}{where}", [.. parameters.List]))
            if ((long)count.ExecuteScalar()! > MaxAggregateRows)
                throw new ODataException(400, "0x8004E023", "AggregateQueryRecordLimit exceeded. Cannot perform this operation.");

        var expressions = new List<(string Alias, string Sql, Schema.Attribute? Column, string Method)>();
        foreach (var item in items)
        {
            var words = item.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words is ["$count", "as", var countAlias]) expressions.Add((countAlias, "COUNT(*)", null, "count"));
            else if (words is [var property, "with", var method, "as", var alias])
            {
                var column = Property(table, property);
                var name = Quote(column.LogicalName);
                expressions.Add((alias, method switch
                {
                    "sum" => $"SUM({name})",
                    "average" => $"AVG({name})",
                    "min" => $"MIN({name}{(column.Kind == Kind.Text ? $" COLLATE {Collation}" : "")})",
                    "max" => $"MAX({name}{(column.Kind == Kind.Text ? $" COLLATE {Collation}" : "")})",
                    "countdistinct" => $"COUNT(DISTINCT {name})",
                    _ => throw ODataException.BadRequest($"$apply: unsupported aggregation method '{method}'."),
                }, column, method));
            }
            else throw ODataException.BadRequest($"$apply: invalid aggregate expression '{item}'.");
        }
        using var command = db.Command($"SELECT {string.Join(", ", expressions.Select(e => e.Sql))} FROM {Quote(table.LogicalName)}{where}", [.. parameters.List]);
        using var reader = command.ExecuteReader();
        reader.Read();
        var result = new JsonObject();
        for (var i = 0; i < expressions.Count; i++)
        {
            var (alias, _, column, method) = expressions[i];
            var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
            result[alias] = value == null ? null
                : method is "count" or "countdistinct" ? JsonValue.Create(Convert.ToInt64(value, CultureInfo.InvariantCulture))
                : method == "average" ? JsonValue.Create(Convert.ToDouble(value, CultureInfo.InvariantCulture))
                : Values.ToJson(column!, value);
        }
        return new JsonObject { ["value"] = new JsonArray(result) };
    }

    // Position de la parenthèse fermant celle ouverte à open (apostrophes des textes respectées)
    static int Closing(string text, int open)
    {
        var (depth, quoted) = (0, false);
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '\'') quoted = !quoted;
            else if (!quoted && text[i] == '(') depth++;
            else if (!quoted && text[i] == ')' && --depth == 0) return i;
        }
        throw ODataException.BadRequest("$apply: unbalanced parentheses.");
    }
}
