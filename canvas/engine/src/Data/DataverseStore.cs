// Table Dataverse lue par la Web API : colonnes de l'app ($select), au plus Dataverse.MaxRows lignes (sans délégation).
// Valeurs au format de ITableStore : choix en libellé (valeurs du .msapr), lookup en Guid (_x_value). Écritures : à venir.
using System.Globalization;
using System.Text.Json;
using PpCanvas.Model;

namespace PpCanvas.Data;

sealed class DataverseStore(HttpClient http, DataSource source, AppData data) : ITableStore
{
    // Colonne et son attribut dans la Web API
    readonly List<(Column Column, string Attribute)> _columns = [.. source.Columns!
        .Where(c => c.Type is "Text" or "Number" or "Boolean" or "Guid" or "Date" or "DateTime" or "Choice" or "Choices" or "Lookup")
        .Select(c => (c, c.Type == "Lookup" ? $"_{c.Logical ?? c.Name}_value" : c.Name))];

    public IReadOnlyList<IReadOnlyDictionary<string, object>> Read()
    {
        var query = $"{source.EntitySet}?$select={string.Join(",", _columns.Select(c => c.Attribute))}&$top={Dataverse.MaxRows}";
        using var response = http.Send(new HttpRequestMessage(HttpMethod.Get, query));
        using var json = JsonDocument.Parse(response.Content.ReadAsStream());
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"{source.Name} : {(json.RootElement.TryGetProperty("error", out var e) ? e.GetProperty("message").GetString() : response.StatusCode)}");
        return [.. json.RootElement.GetProperty("value").EnumerateArray().Select(Row)];
    }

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
        "Text" => value.GetString(),
        "Number" => value.GetDouble(),
        "Boolean" => value.GetBoolean(),
        "Guid" or "Lookup" => value.GetGuid(),
        "Date" => DateTime.ParseExact(value.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture),
        "DateTime" => value.GetDateTime(),
        // Oui/Non : valeur booléenne, libellés sous « 1 » et « 0 »
        "Choice" => Label(column, value.ValueKind switch
        {
            JsonValueKind.True => "1",
            JsonValueKind.False => "0",
            _ => value.GetInt32().ToString(CultureInfo.InvariantCulture),
        }),
        "Choices" => value.GetString()!.Split(',').Select(v => Label(column, v)).OfType<string>().ToList(),
        _ => null,
    };

    string? Label(Column column, string value) =>
        column.OptionSet != null && data.OptionValues.TryGetValue(column.OptionSet, out var labels) ? labels.GetValueOrDefault(value) : null;

    public Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values) => throw Unsupported();

    public Task UpdateAsync(Guid key, IReadOnlyDictionary<string, object?> changes) => throw Unsupported();

    public Task DeleteAsync(Guid key) => throw Unsupported();

    static NotSupportedException Unsupported() => new("écriture sur Dataverse en direct non prise en charge");
}
