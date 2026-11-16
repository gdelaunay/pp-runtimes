// Lecture d'une table, comme Dataverse : $select, $filter, $orderby, $top, $expand des lookups, valeurs mises en forme, pages
// (Prefer: odata.maxpagesize, @odata.nextLink) ; lignes liées à une ligne (navigation 1-N ou N-N) ; agrégats par
// $apply=[filter(…)/]aggregate(…). Sémantique relevée en direct (DataverseTests du runtime canvas) : textes
// comparés sans casse ni accents ; colonne vide différente de toute valeur (ne vrai), ni inférieure ni supérieure, triée avant
// les valeurs (après en ordre décroissant) ; agrégat refusé au-delà de MaxAggregateRows lignes.
using System.Globalization;
using System.Text.Json.Nodes;
using Dataworld.Api;
using Dataworld.Schema;
using Dataworld.Storage;
using Microsoft.Data.Sqlite;
using static Dataworld.Storage.Database;

namespace Dataworld.OData;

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

    // Options d'une lecture : $select, $filter, $orderby, $top ; $expand : lookups (<navigation>[($select=…)]) ; Formatted :
    // valeurs mises en forme (Prefer: odata.include-annotations, OData.Community.Display.V1.FormattedValue)
    public sealed record Read(string? Select = null, string? Filter = null, string? OrderBy = null, int? Top = null, string? Expand = null, bool Formatted = false);

    // Lignes liées à une ligne (navigation) : condition SQL sur $scope, l'identifiant de cette ligne
    public sealed record Scope(string Sql, Guid Id);

    const string FormattedValue = "@OData.Community.Display.V1.FormattedValue";

    // Lignes d'une page ; next : position de la page suivante (null : dernière page)
    public static (List<JsonObject> Rows, int? Next) Rows(Database db, Table table, Read read, int skip, int pageSize, Scope? scope = null)
    {
        var expands = Expands(db, table, read.Expand);
        var columns = Columns(table, read.Select, expands);
        var parameters = new Parameters();
        var conditions = new List<string>();
        if (scope != null)
        {
            conditions.Add(scope.Sql);
            parameters.List.Add(("$scope", Values.Guid(scope.Id)));
        }
        if (!string.IsNullOrWhiteSpace(read.Filter)) conditions.Add(Sql(table, Filter.Parse(read.Filter), parameters));
        var limit = read.Top ?? pageSize + 1;
        var sql = $"SELECT {string.Join(", ", columns.Select(c => Quote(c.LogicalName)))} FROM {Quote(table.LogicalName)}"
            + (conditions.Count > 0 ? $" WHERE {string.Join(" AND ", conditions)}" : "") + OrderBy(table, read.OrderBy) + $" LIMIT {limit} OFFSET {skip}";
        var rows = new List<JsonObject>();
        using (var command = db.Command(sql, [.. parameters.List]))
        using (var reader = command.ExecuteReader())
            while (reader.Read()) rows.Add(Row(table, columns, reader));
        var names = new Names();
        foreach (var row in rows) Complete(db, table, row, columns, expands, read.Formatted, names);
        if (read.Top != null || rows.Count <= pageSize) return (rows, null);
        rows.RemoveAt(rows.Count - 1);
        return (rows, skip + pageSize);
    }

    // Ligne d'après sa clé ; null si absente
    public static JsonObject? Row(Database db, Table table, Guid id, Read read)
    {
        var expands = Expands(db, table, read.Expand);
        var columns = Columns(table, read.Select, expands);
        JsonObject? row;
        using (var command = db.Command($"SELECT {string.Join(", ", columns.Select(c => Quote(c.LogicalName)))} FROM {Quote(table.LogicalName)} WHERE {Quote(table.PrimaryId)} = $id",
            ("$id", Values.Guid(id))))
        using (var reader = command.ExecuteReader())
            row = reader.Read() ? Row(table, columns, reader) : null;
        if (row != null) Complete(db, table, row, columns, expands, read.Formatted, new());
        return row;
    }

    // Colonnes lues : celles de $select, et les lookups développés par $expand
    static List<Schema.Attribute> Columns(Table table, string? select, List<(Relationship Lookup, Table Target, string? Select)> expands) =>
        [.. Select(table, select).Concat(expands.Select(e => table.Attribute(e.Lookup.Attribute)!)).Distinct()];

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

    // $expand : lookups seulement, vers une table connue ; options imbriquées : $select
    static List<(Relationship Lookup, Table Target, string? Select)> Expands(Database db, Table table, string? expand)
    {
        var result = new List<(Relationship, Table, string?)>();
        foreach (var item in Split(expand ?? ""))
        {
            var open = item.IndexOf('(');
            var navigation = open < 0 ? item : item[..open].Trim();
            var lookup = table.Lookups.FirstOrDefault(l => l.Navigation == navigation)
                ?? throw ODataException.BadRequest($"$expand: '{navigation}' is not a single-valued navigation property of '{table.ODataType}' supported by Dataworld.");
            var target = db.Table(lookup.Target) ?? throw ODataException.BadRequest($"$expand: table '{lookup.Target}' unknown to Dataworld.");
            string? select = null;
            if (open >= 0)
                foreach (var option in item[(open + 1)..^1].Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                    select = option.StartsWith("$select=", StringComparison.Ordinal) ? option["$select=".Length..]
                        : throw ODataException.BadRequest($"$expand: only $select is supported in '{item}'.");
            result.Add((lookup, target, select));
        }
        return result;
    }

    // Éléments d'une liste séparée par des virgules, hors parenthèses
    internal static List<string> Split(string text)
    {
        var items = new List<string>();
        var (depth, start) = (0, 0);
        for (var i = 0; i <= text.Length; i++)
        {
            if (i < text.Length && text[i] == '(') depth++;
            else if (i < text.Length && text[i] == ')') depth--;
            else if (i == text.Length || text[i] == ',' && depth == 0)
            {
                if (text[start..i].Trim() is { Length: > 0 } item) items.Add(item);
                start = i + 1;
            }
        }
        return items;
    }

    // Lignes visées par les lookups développés ; valeurs mises en forme : libellés des choix et booléens, nom principal de la
    // ligne visée par un lookup
    static void Complete(Database db, Table table, JsonObject row, List<Schema.Attribute> columns,
        List<(Relationship Lookup, Table Target, string? Select)> expands, bool formatted, Names names)
    {
        foreach (var (lookup, target, select) in expands)
            row[lookup.Navigation] = Guid.TryParse((string?)row[$"_{lookup.Attribute}_value"], out var id) ? Row(db, target, id, new Read(select)) : null;
        if (!formatted) return;
        foreach (var column in columns)
        {
            var value = row[column.ODataName];
            if (value == null) continue;
            string? Label(int v) => column.Options?.FirstOrDefault(o => o.Value == v)?.Label;
            var text = column.Kind switch
            {
                Kind.Choice => Label((int)value),
                Kind.Boolean => Label((bool)value ? 1 : 0),
                Kind.Choices => string.Join("; ", ((string)value!).Split(',').Select(v => Label(int.Parse(v, CultureInfo.InvariantCulture)) ?? v)),
                Kind.Lookup => Name(db, table, column, (string)value!, names),
                _ => null,
            };
            if (text != null) row[column.ODataName + FormattedValue] = text;
        }
    }

    // Noms déjà lus pendant une requête, par lookup et ligne visée
    sealed class Names : Dictionary<(string Lookup, string Id), string?>;

    // Nom principal de la ligne visée par un lookup, d'après sa table (lookup polymorphe : première table qui a la ligne)
    static string? Name(Database db, Table table, Schema.Attribute lookup, string id, Names names)
    {
        if (names.TryGetValue((lookup.LogicalName, id), out var known)) return known;
        string? found = null;
        foreach (var relationship in table.Lookups.Where(l => l.Attribute == lookup.LogicalName))
            if (db.Table(relationship.Target) is { PrimaryName: { } name } target)
            {
                using var command = db.Command($"SELECT {Quote(name)} FROM {Quote(target.LogicalName)} WHERE {Quote(target.PrimaryId)} = $id", ("$id", Values.Guid(Guid.Parse(id))));
                if (command.ExecuteScalar() is string text)
                {
                    found = text;
                    break;
                }
            }
        return names[(lookup.LogicalName, id)] = found;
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
