// Valeur d'une colonne : JSON de la Web API ↔ stockage SQLite (Schema/Kind), littéral de $filter → stockage. Écriture vérifiée
// comme par Dataverse : type, longueur maximale, bornes, options d'un choix ; décimal arrondi à sa précision.
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dataworld.Api;
using Dataworld.OData;
using Dataworld.Schema;

namespace Dataworld.Storage;

static class Values
{
    public static string Date(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string DateTime(DateTime d) => d.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public static byte[] Guid(Guid g) => g.ToByteArray();

    // Stockage → JSON
    public static JsonNode? ToJson(Schema.Attribute a, object? stored) => stored switch
    {
        null or DBNull => null,
        byte[] bytes => new Guid(bytes).ToString(),
        long n when a.Kind == Kind.Boolean => n != 0,
        long n when a.Kind == Kind.Decimal => (double)n,
        long n when a.Kind == Kind.Choice => (int)n,
        long n => n,
        double d => d,
        string s => s,
        _ => throw new InvalidOperationException(T($"{a.LogicalName} : valeur stockée inattendue ({stored.GetType().Name})")),
    };

    // JSON d'une écriture → stockage (lookups exclus : @odata.bind)
    public static object? FromJson(Table table, Schema.Attribute a, JsonNode? value)
    {
        if (value == null) return null;
        var kind = value.GetValueKind();
        try
        {
            switch (a.Kind)
            {
                case Kind.Text when kind == JsonValueKind.String:
                    var text = value.GetValue<string>();
                    if (a.MaxLength is { } max && text.Length > max)
                        throw ODataException.Validation($"The length of the '{a.LogicalName}' attribute of the '{table.LogicalName}' entity exceeded the maximum allowed length of '{max}'.");
                    return text;
                case Kind.Integer when kind == JsonValueKind.Number && value.GetValue<double>() is var n && n == Math.Floor(n):
                    return (long)Range(table, a, n);
                case Kind.Decimal when kind == JsonValueKind.Number:
                    var d = Range(table, a, value.GetValue<double>());
                    return a.Precision is { } precision ? Math.Round(d, precision, MidpointRounding.AwayFromZero) : d;
                case Kind.Boolean when kind is JsonValueKind.True or JsonValueKind.False:
                    return kind == JsonValueKind.True ? 1L : 0L;
                case Kind.Date when kind == JsonValueKind.String:
                    return Date(System.DateTime.Parse(value.GetValue<string>(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal));
                case Kind.DateTime when kind == JsonValueKind.String:
                    return DateTime(System.DateTime.Parse(value.GetValue<string>(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal));
                case Kind.Guid when kind == JsonValueKind.String:
                    return Guid(System.Guid.Parse(value.GetValue<string>()));
                case Kind.Choice when kind == JsonValueKind.Number:
                    return (long)Option(table, a, value.GetValue<int>());
                case Kind.Choices when kind == JsonValueKind.String:
                    var options = value.GetValue<string>().Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                        .Select(o => Option(table, a, int.Parse(o, CultureInfo.InvariantCulture))).Distinct().ToList();
                    return options.Count > 0 ? string.Join(",", options.Order()) : null;
            }
        }
        catch (Exception e) when (e is FormatException or InvalidOperationException or OverflowException) { }
        throw ODataException.BadRequest($"Cannot convert the literal '{value.ToJsonString()}' to the expected type of '{a.LogicalName}'.");
    }

    static double Range(Table table, Schema.Attribute a, double value)
    {
        if (value < (a.MinValue ?? double.MinValue) || value > (a.MaxValue ?? double.MaxValue))
            throw ODataException.Validation($"The value {value.ToString(CultureInfo.InvariantCulture)} of '{a.LogicalName}' on record of type '{table.LogicalName}' is outside the valid range. Accepted Values: {a.MinValue} to {a.MaxValue}");
        return value;
    }

    static int Option(Table table, Schema.Attribute a, int value)
    {
        if (a.Options is { Count: > 0 } options && !options.Any(o => o.Value == value))
            throw ODataException.Validation($"The value {value} of '{a.LogicalName}' on record of type '{table.LogicalName}' is outside the valid range. Accepted Values: {string.Join(",", options.Select(o => o.Value))}");
        return value;
    }

    // Littéral de $filter → stockage, d'après le type de la colonne comparée
    public static object Literal(Table table, Schema.Attribute a, Literal literal) => (a.Kind, literal.Kind, literal.Value) switch
    {
        (Kind.Text or Kind.Choices, LiteralKind.String, string s) => s,
        // Décimal face à une colonne entière : refusé, pas tronqué
        (Kind.Integer or Kind.Choice, LiteralKind.Number, double n) when n == Math.Floor(n) => (long)n,
        (Kind.Decimal, LiteralKind.Number, double n) => n,
        (Kind.Boolean, LiteralKind.Boolean, bool b) => b ? 1L : 0L,
        (Kind.Boolean, LiteralKind.Number, double n) => n != 0 ? 1L : 0L,
        (Kind.Guid or Kind.Lookup, LiteralKind.Guid, Guid g) => Guid(g),
        (Kind.Date, LiteralKind.Date, string s) => s,
        (Kind.Date, LiteralKind.DateTime, System.DateTime d) => Date(d),
        (Kind.DateTime, LiteralKind.DateTime, System.DateTime d) => DateTime(d),
        (Kind.DateTime, LiteralKind.Date, string s) => s + "T00:00:00Z",
        _ => throw ODataException.BadRequest(
            $"A binary operator with incompatible types was detected. Found operand types '{a.Kind}' and '{literal.Kind}' for property '{a.ODataName}' of '{table.ODataType}'."),
    };
}
