// Valeurs Power Fx ↔ JSON du protocole de l'UI : vide → null, erreur → {"error": …}, couleur → "#rrggbbaa", date → ISO, enum →
// sa valeur, contrôle → son nom, record → objet, table → tableau. Depuis l'UI : texte, nombre, booléen, null
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Hosting;

static class JsonValues
{
    public static JsonNode? ToJson(FormulaValue value, int depth = 3) => value switch
    {
        BlankValue => null,
        ErrorValue e => new JsonObject { ["error"] = Runtime.Errors(e) },
        StringValue s => s.Value,
        NumberValue n => n.Value,
        DecimalValue d => d.Value,
        BooleanValue b => b.Value,
        ColorValue c => $"#{c.Value.R:x2}{c.Value.G:x2}{c.Value.B:x2}{c.Value.A:x2}",
        DateValue d => d.GetConvertedValue(null).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTimeValue d => d.GetConvertedValue(null).ToString("o", CultureInfo.InvariantCulture),
        TimeValue t => t.Value.ToString("c", CultureInfo.InvariantCulture),
        GuidValue g => g.Value.ToString(),
        OptionSetValue o => o.Option,
        ControlRecord c => c.Element.Name,
        RecordValue when depth == 0 => null,
        RecordValue r => new JsonObject(r.Fields.Select(f => KeyValuePair.Create(f.Name, ToJson(f.Value, depth - 1)))),
        TableValue when depth == 0 => null,
        TableValue t => new JsonArray([.. t.Rows.Select(r => r.IsValue ? ToJson(r.Value, depth - 1) : r.IsError ? ToJson(r.Error, depth - 1) : null)]),
        _ => Convert.ToString(value.ToObject(), CultureInfo.InvariantCulture),
    };

    // Valeur relue au type attendu (lignes de SaveData gardées par le navigateur) : la forme de ToJson ; ce qui ne se lit pas
    // au type est vide
    public static FormulaValue FromJson(JsonNode? node, FormulaType type)
    {
        if (node == null) return FormulaValue.NewBlank(type);
        string? text = node.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : null;
        double? number = node.GetValueKind() == JsonValueKind.Number ? node.GetValue<double>() : null;
        var invariant = CultureInfo.InvariantCulture;
        return type switch
        {
            StringType when text != null => FormulaValue.New(text),
            NumberType when number is { } n => FormulaValue.New(n),
            DecimalType when number is { } n => FormulaValue.New((decimal)n),
            BooleanType when node.GetValueKind() is JsonValueKind.True or JsonValueKind.False => FormulaValue.New(node.GetValue<bool>()),
            DateType when DateTime.TryParse(text, invariant, DateTimeStyles.None, out var d) => FormulaValue.NewDateOnly(d.Date),
            DateTimeType when DateTime.TryParse(text, invariant, DateTimeStyles.RoundtripKind, out var d) => FormulaValue.New(d),
            TimeType when TimeSpan.TryParse(text, invariant, out var t) => FormulaValue.New(t),
            GuidType when Guid.TryParse(text, out var g) => FormulaValue.New(g),
            ColorType when text is ['#', ..] && uint.TryParse(text[1..], NumberStyles.HexNumber, invariant, out var c) && text.Length == 9 =>
                FormulaValue.New(System.Drawing.Color.FromArgb((int)(c & 0xff), (int)(c >> 24), (int)((c >> 16) & 0xff), (int)((c >> 8) & 0xff))),
            OptionSetValueType o when text != null && o.TryGetValue(new Microsoft.PowerFx.Core.Utils.DName(text), out var option) => option,
            RecordType r when node is JsonObject fields =>
                FormulaValue.NewRecordFromFields(r, r.FieldNames.Select(f => new NamedValue(f, FromJson(fields[f], r.GetFieldType(f))))),
            TableType t when node is JsonArray rows =>
                FormulaValue.NewTable(t.ToRecord(), rows.Select(row => FromJson(row, t.ToRecord())).OfType<RecordValue>()),
            _ => FormulaValue.NewBlank(type),
        };
    }

    public static FormulaValue FromJson(JsonNode? node) => node?.GetValueKind() switch
    {
        JsonValueKind.String => FormulaValue.New(node.GetValue<string>()),
        JsonValueKind.Number => FormulaValue.New(node.GetValue<double>()),
        JsonValueKind.True => FormulaValue.New(true),
        JsonValueKind.False => FormulaValue.New(false),
        _ => FormulaValue.NewBlank(),
    };
}
