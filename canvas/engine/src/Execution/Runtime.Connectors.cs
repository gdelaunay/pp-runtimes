// Appels des connecteurs (Typing/ConnectorFunction) : arguments convertis en JSON d'après leur valeur, exécutés par le service
// de l'exécution (RunContext.Connectors : simulé par défaut, Data/ConnectorClient en direct), réponse convertie d'après le
// type de l'opération : champs absents vides, champs en trop ignorés. Refus du service : erreur ErrorKind.Network, avec son
// message ; réponse d'un autre type que celui de la WADL : erreur ErrorKind.InvalidJSON.
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Execution;

sealed partial class Runtime : IConnectorHost
{
    public async Task<FormulaValue> InvokeAsync(Connector connector, Operation operation, IReadOnlyList<FormulaValue> args, FormulaType returnType)
    {
        var named = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
        var required = operation.Params.Where(p => p.Required).ToList();
        for (var i = 0; i < required.Count; i++)
        {
            if (required[i].In != ParamLocation.Binary) named[required[i].Name] = Json(args[i]);
            // Corps binaire : les octets de l'image ou du média, en data URI
            else if (await ImageBytesAsync(args[i]) is { } bytes) named[required[i].Name] = $"data:application/octet-stream;base64,{Convert.ToBase64String(bytes)}";
            else return FormulaValue.NewError(new ExpressionError { Kind = ErrorKind.InvalidArgument, Message = T($"{connector.Name}.{operation.Name} : fichier introuvable") }, returnType);
        }
        if (args.Count > required.Count && args[^1] is RecordValue options)
            foreach (var field in options.Fields.Where(f => f.Value is not BlankValue)) named[field.Name] = Json(field.Value);
        JsonNode? response;
        try { response = await (_context.Connectors ?? SimulatedConnectors.Empty).InvokeAsync(connector, operation, named); }
        catch (RejectedException e)
        {
            return FormulaValue.NewError(new ExpressionError { Kind = ErrorKind.Network, Message = e.Message }, returnType);
        }
        if (operation.Response == null) return FormulaValue.New(true);
        try { return Value(response, returnType); }
        catch (JsonException e)
        {
            return FormulaValue.NewError(new ExpressionError { Kind = ErrorKind.InvalidJSON, Message = T($"{connector.Name}.{operation.Name} : réponse invalide ({e.Message})") }, returnType);
        }
    }

    // Valeur Power Fx → JSON : table à une colonne Value en tableau de scalaires, date en ISO 8601
    static JsonNode? Json(FormulaValue value) => value switch
    {
        BlankValue => null,
        StringValue s => s.Value,
        NumberValue n => n.Value,
        DecimalValue d => d.Value,
        BooleanValue b => b.Value,
        DateValue d => d.GetConvertedValue(null).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTimeValue d => d.GetConvertedValue(null).ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
        GuidValue g => g.Value.ToString(),
        OptionSetValue o => o.Option,
        RecordValue r => new JsonObject(r.Fields.Where(f => f.Value is not BlankValue).Select(f => KeyValuePair.Create(f.Name, Json(f.Value)))),
        TableValue t => new JsonArray([.. t.Rows.Select(row => row.Value is RecordValue { Type.FieldNames: var names } r && names.Count() == 1 && names.First() == "Value"
            ? Json(r.GetField("Value")) : Json(row.ToFormulaValue()))]),
        _ => JsonValue.Create(value.ToObject()?.ToString()),
    };

    // JSON → valeur du type attendu ; JsonException si le JSON ne correspond pas
    public static FormulaValue Value(JsonNode? json, FormulaType type) => (type, json) switch
    {
        (_, null) => FormulaValue.NewBlank(type),
        (RecordType record, JsonObject o) => FormulaValue.NewRecordFromFields(record,
            record.FieldNames.Select(name => new NamedValue(name, Value(o[name], record.GetFieldType(name))))),
        (TableType table, JsonArray a) => FormulaValue.NewTable(table.ToRecord(), a.Select(item => (RecordValue)(item is JsonObject
            ? Value(item, table.ToRecord())
            : FormulaValue.NewRecordFromFields(table.ToRecord(), new NamedValue("Value", Value(item, table.ToRecord().GetFieldType("Value"))))))),
        (_, JsonValue v) when type == FormulaType.String && v.TryGetValue<string>(out var s) => FormulaValue.New(s),
        (_, JsonValue v) when type == FormulaType.Number && v.TryGetValue<double>(out var n) => FormulaValue.New(n),
        (_, JsonValue v) when type == FormulaType.Boolean && v.TryGetValue<bool>(out var b) => FormulaValue.New(b),
        (_, JsonValue v) when type == FormulaType.DateTime && v.TryGetValue<string>(out var s)
            && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) =>
            FormulaValue.New(DateTime.SpecifyKind(d, DateTimeKind.Utc).ToLocalTime()),
        (_, JsonValue v) when type == FormulaType.Date && v.TryGetValue<string>(out var s)
            && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) => FormulaValue.NewDateOnly(d.Date),
        _ when type == FormulaType.UntypedObject => FormulaValue.New(new Microsoft.PowerFx.Functions.JsonUntypedObject(JsonDocument.Parse(json.ToJsonString()).RootElement)),
        _ => throw new JsonException(T($"{type._type.GetKindString()} attendu : {json.ToJsonString()}")),
    };
}
