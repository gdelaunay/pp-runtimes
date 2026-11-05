// Liste d'un connecteur tabulaire (SharePoint), telle que Studio l'enregistre dans le .msapr (source ConnectedDataSourceInfo) :
// schéma JSON des lignes et capacités de délégation (DataEntityMetadataJson), noms d'affichage des colonnes
// (ConnectedDataSourceInfoNameMapping). Colonnes internes (x-ms-visibility) ignorées ; objet (choix, personne, image) en
// record de ses champs ; tableau non pris en charge (non typé).
using System.Text.Json.Nodes;
using PpCanvas.Model;
using static PpCanvas.Loading.Msapr;

namespace PpCanvas.Loading;

static class Cdp
{
    public static DataSource? Read(JsonObject source)
    {
        var name = Str(source["Name"]);
        var table = Str(source["TableName"]);
        var metadata = table == null ? null : Embedded(Embedded(source["DataEntityMetadataJson"])?[table]);
        if (name == null || table == null || metadata?["schema"]?["items"] is not JsonObject items || items["properties"] is not JsonObject properties) return null;
        var names = Embedded(source["ConnectedDataSourceInfoNameMapping"]) as JsonObject;
        var required = Array(items["required"]).Select(Str).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var columns = Columns(properties, names, required);

        var capabilities = metadata["x-ms-capabilities"];
        var nonFilterable = Array(capabilities?["filterRestrictions"]?["nonFilterableProperties"]).Select(Str).OfType<string>().ToHashSet();
        var unsortable = Array(capabilities?["sortRestrictions"]?["unsortableProperties"]).Select(Str).OfType<string>().ToHashSet();
        var filters = new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal);
        var sortable = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (column, schema) in properties)
        {
            if (!nonFilterable.Contains(column) && Array(schema?["x-ms-capabilities"]?["filterFunctions"]).Select(Str).OfType<string>().ToHashSet() is { Count: > 0 } functions)
                filters[column] = functions;
            if (!unsortable.Contains(column) && Str(schema?["x-ms-sort"])?.Contains("asc") == true) sortable.Add(column);
        }
        var tabular = new Tabular(Str(source["ApiId"])?.Split('/')[^1] ?? "", Str(source["DatasetName"]) ?? "", table,
            Array(capabilities?["filterFunctionSupport"]).Select(Str).OfType<string>().ToHashSet(StringComparer.Ordinal), filters, sortable);
        var key = properties.FirstOrDefault(p => Str(p.Value?["x-ms-keyType"]) == "primary").Key;
        return new DataSource(name, null, columns, key, properties.ContainsKey("Title") ? "Title" : null, Tabular: tabular);
    }

    static List<Column> Columns(JsonObject properties, JsonObject? names, IReadOnlySet<string> required) =>
        [.. properties.Where(p => !p.Key.StartsWith('@') && Str(p.Value?["x-ms-visibility"]) != "internal" && p.Value is JsonObject)
            .Select(p => Column(p.Key, (JsonObject)p.Value!, names, required))];

    static Column Column(string name, JsonObject schema, JsonObject? names, IReadOnlySet<string> required)
    {
        var fields = schema["properties"] is JsonObject properties ? Columns(properties, null, new HashSet<string>()) : null;
        var type = (Str(schema["type"]), Str(schema["format"])) switch
        {
            ("string", "date-time") => "DateTime",
            ("string", "date") => "Date",
            ("string", _) => "Text",
            ("number" or "integer", _) => "Number",
            ("boolean", _) => "Boolean",
            _ when fields != null => "Record",
            _ => "Untyped",
        };
        var display = Str(names?[name]);
        return new Column(name, display != name ? display : null, type, Required: required.Contains(name), MaxLength: Number(schema["maxLength"]),
            Fields: type == "Record" ? fields : null, ReadOnly: Str(schema["x-ms-permission"]) == "read-only");
    }
}
