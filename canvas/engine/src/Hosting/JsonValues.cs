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

    public static FormulaValue FromJson(JsonNode? node) => node?.GetValueKind() switch
    {
        JsonValueKind.String => FormulaValue.New(node.GetValue<string>()),
        JsonValueKind.Number => FormulaValue.New(node.GetValue<double>()),
        JsonValueKind.True => FormulaValue.New(true),
        JsonValueKind.False => FormulaValue.New(false),
        _ => FormulaValue.NewBlank(),
    };
}
