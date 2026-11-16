// Réponses simulées des connecteurs d'une app : tests/connectors/*.yaml, un fichier par connecteur (fichiers commençant par
// « _ » ignorés), lus et vérifiés d'après la WADL de l'app (opérations, paramètres, types des réponses), toutes les erreurs
// levées ensemble avant l'exécution. Appel d'une opération : premier cas dont Args correspond aux arguments passés.
//
//   Connector: Utilisateursd’Office365   # nom dans l'app, ou de l'API (office365users) ; défaut : nom du fichier
//   Operations:
//     MyProfileV2:                       # un cas, ou une liste de cas
//       Response: { displayName: Alice }
//     UserProfileV2:
//       - Args: { id: bob@contoso.com }  # paramètres obligatoires ou optionnels ; sans Args : tout appel
//         Response: { displayName: Bob }
//       - Error: Utilisateur introuvable # appel refusé : erreur de la formule
using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Loading;
using PpCanvas.Model;
using PpCanvas.Typing;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace PpCanvas.Testing;

static class ConnectorData
{
    public static SimulatedConnectors Load(string appDir, AppData data)
    {
        var dir = Path.Combine(appDir, "tests", "connectors");
        var result = new Dictionary<string, IReadOnlyDictionary<string, IReadOnlyList<ConnectorCase>>>(StringComparer.Ordinal);
        if (!Directory.Exists(dir)) return new SimulatedConnectors(result);
        var errors = new List<string>();
        var files = Directory.EnumerateFiles(dir).Where(f => Path.GetExtension(f).ToLowerInvariant() is ".yaml" or ".yml" && !Path.GetFileName(f).StartsWith('_'))
            .Order(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var at = Path.GetRelativePath(appDir, file).Replace('\\', '/');
            YamlMappingNode root;
            try
            {
                var yaml = new YamlStream();
                using var reader = new StreamReader(file);
                yaml.Load(reader);
                root = yaml.Documents.FirstOrDefault()?.RootNode as YamlMappingNode ?? throw new InvalidDataException(T($"clés Connector et Operations attendues"));
            }
            catch (Exception e) when (e is InvalidDataException or YamlException)
            {
                errors.Add($"{at} : {e.Message}");
                continue;
            }
            var unknown = root.Children.Keys.Select(Text).Except(["Connector", "Operations"]).ToList();
            if (unknown.Count > 0) errors.Add(T($"{at} : clé(s) inconnue(s) {string.Join(", ", unknown)} (Connector, Operations)"));
            var name = Child(root, "Connector") is YamlScalarNode c ? c.Value! : Path.GetFileNameWithoutExtension(file);
            var connector = data.Connectors.FirstOrDefault(x => new[] { x.Name, x.Api, x.Api.Replace("shared_", "") }.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)));
            if (connector == null)
            {
                errors.Add(T($"{at} : connecteur {name} absent de l'app (connecteurs : {(data.Connectors.Count > 0 ? string.Join(", ", data.Connectors.Select(x => x.Name)) : T($"aucun"))})"));
                continue;
            }
            var operations = new Dictionary<string, IReadOnlyList<ConnectorCase>>(StringComparer.Ordinal);
            foreach (var (key, value) in Entries(Child(root, "Operations")))
            {
                var where = $"{at}, {Text(key)}";
                if (connector.Operations.FirstOrDefault(o => o.Name == Text(key)) is not { } operation)
                {
                    errors.Add(T($"{where} : opération inconnue de {connector.Name}"));
                    continue;
                }
                var cases = value is YamlSequenceNode list ? list.Children : [value];
                operations[operation.Name] = [.. cases.Select((node, i) => Case(connector, operation, node, cases.Count > 1 ? $"{where}, cas {i + 1}" : where, errors))];
            }
            result[connector.Name] = operations;
        }
        if (errors.Count > 0) throw new InvalidDataException(T($"Réponses simulées invalides :\n{string.Join("\n", errors.Select(e => $"  {e}"))}"));
        return new SimulatedConnectors(result);
    }

    static ConnectorCase Case(Connector connector, Operation operation, YamlNode node, string where, List<string> errors)
    {
        if (node is not YamlMappingNode map)
        {
            errors.Add(T($"{where} : Args, Response ou Error attendus"));
            return new ConnectorCase(null, null, null);
        }
        var unknown = map.Children.Keys.Select(Text).Except(["Args", "Response", "Error"]).ToList();
        if (unknown.Count > 0) errors.Add(T($"{where} : clé(s) inconnue(s) {string.Join(", ", unknown)} (Args, Response, Error)"));
        Dictionary<string, JsonNode?>? args = null;
        if (Child(map, "Args") is { } argsNode)
        {
            args = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
            foreach (var (key, value) in Entries(argsNode))
            {
                if (operation.Params.FirstOrDefault(p => p.Name == Text(key)) is { } param)
                    args[param.Name] = Json(value, ConnectorFunction.Type(connector, param.Type), $"{where}, Args.{param.Name}", errors);
                else
                    errors.Add(T($"{where} : Args : paramètre {Text(key)} inconnu ({string.Join(", ", operation.Params.Select(p => p.Name))})"));
            }
        }
        JsonNode? response = null;
        if (Child(map, "Response") is { } responseNode)
        {
            if (operation.Response == null) errors.Add(T($"{where} : Response : l'opération ne renvoie rien"));
            else response = Json(responseNode, ConnectorFunction.Type(connector, operation.Response), $"{where}, Response", errors);
        }
        var error = Child(map, "Error") is YamlScalarNode e ? e.Value : null;
        return new ConnectorCase(args, response, error);
    }

    // YAML → JSON du type attendu (texte, nombre, booléen, date, record, table) ; objet non typé : valeurs simples devinées
    static JsonNode? Json(YamlNode node, FormulaType type, string where, List<string> errors)
    {
        JsonNode? Fail(string expected)
        {
            errors.Add($"{where} : {expected}");
            return null;
        }
        if (node is YamlScalarNode { Style: ScalarStyle.Plain, Value: null or "" or "~" or "null" }) return null;
        switch (type)
        {
            case RecordType record when node is YamlMappingNode map:
                var o = new JsonObject();
                foreach (var (key, value) in map.Children)
                {
                    if (record.FieldNames.Contains(Text(key))) o[Text(key)] = Json(value, record.GetFieldType(Text(key)), $"{where}.{Text(key)}", errors);
                    else errors.Add(T($"{where} : champ {Text(key)} inconnu"));
                }
                return o;
            case RecordType:
                return Fail(T($"record attendu"));
            case TableType table when node is YamlSequenceNode list:
                var row = table.ToRecord();
                var scalar = row.FieldNames.SequenceEqual(["Value"]);
                return new JsonArray([.. list.Children.Select((item, i) => Json(item, scalar ? row.GetFieldType("Value") : row, $"{where}[{i}]", errors))]);
            case TableType:
                return Fail(T($"liste attendue"));
        }
        if (type == FormulaType.UntypedObject) return Untyped(node);
        if (node is not YamlScalarNode { Value: { } text }) return Fail(T($"valeur simple attendue"));
        if (type == FormulaType.String) return text;
        if (type == FormulaType.Number)
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : Fail(T($"nombre attendu"));
        if (type == FormulaType.Boolean) return bool.TryParse(text, out var b) ? b : Fail(T($"booléen attendu (true, false)"));
        if (type == FormulaType.DateTime || type == FormulaType.Date)
            return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ? text : Fail(T($"date attendue (2026-11-05, 2026-11-05T10:00:00Z)"));
        return Fail(T($"{type._type.GetKindString()} attendu"));
    }

    static JsonNode? Untyped(YamlNode node) => node switch
    {
        YamlMappingNode map => new JsonObject(map.Children.Select(c => KeyValuePair.Create(Text(c.Key), Untyped(c.Value)))),
        YamlSequenceNode list => new JsonArray([.. list.Children.Select(Untyped)]),
        YamlScalarNode { Style: not ScalarStyle.Plain, Value: var text } => text,
        YamlScalarNode { Value: var text } when double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) => n,
        YamlScalarNode { Value: var text } when bool.TryParse(text, out var b) => b,
        YamlScalarNode { Value: var text } => text,
        _ => null,
    };

    static IEnumerable<KeyValuePair<YamlNode, YamlNode>> Entries(YamlNode? node) => (node as YamlMappingNode)?.Children ?? Enumerable.Empty<KeyValuePair<YamlNode, YamlNode>>();

    static YamlNode? Child(YamlMappingNode map, string key) => map.Children.FirstOrDefault(c => Text(c.Key) == key).Value;

    static string Text(YamlNode node) => (node as YamlScalarNode)?.Value ?? "";
}
