// Données de test d'une app : tests/data/*.yaml et *.csv, au format de `pp data` (docs/fr/data.md de pp-toolkit), un fichier par
// table Dataverse ou table d'un connecteur tabulaire (fichiers commençant par « _ » ignorés). Lues et vérifiées d'après les tables de l'app
// (.msapr), toutes les erreurs levées ensemble avant l'exécution. Sortie (RunContext.Data) : lignes par table ; choix en
// libellé, lookup en GUID de la ligne visée, colonne record (choix SharePoint…) par sa valeur (Value) ou { champ: valeur } ;
// clé primaire toujours renseignée (générée à défaut : GUID, ou numéro suivant d'une liste).
// Table : clé Table du YAML, sinon nom du fichier (nom, nom logique ou jeu d'entités). Colonne : nom dans les formules, nom
// logique, nom d'affichage, ou nom logique sans préfixe d'éditeur (Code → pptst_code). Lookup : GUID de la ligne visée, valeur
// de son nom principal ou { colonne: valeur }, parmi les données de test.
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PpCanvas.Data;
using PpCanvas.Loading;
using PpCanvas.Model;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace PpCanvas.Testing;

static partial class TestData
{
    // Enregistrement lu : Id (YAML), valeurs brutes (texte, null, liste, { colonne: valeur }), associations N-N, emplacement pour les erreurs
    sealed record RawRecord(string? Id, List<(string Key, object? Value)> Values, string Where, Dictionary<string, object?>? ManyToMany = null);

    sealed record Lookup(Column Column, object Ref, string Where);

    [GeneratedRegex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$", RegexOptions.IgnoreCase)]
    private static partial Regex Guid();

    static bool Same(string? a, string? b) => a != null && b != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>> Load(string appDir, AppData data) =>
        Load(appDir, data, out _);

    public static IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>> Load(string appDir, AppData data,
        out IReadOnlyList<SeedAssociation> associations)
    {
        var dir = Path.Combine(appDir, "tests", "data");
        var result = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>>(StringComparer.Ordinal);
        associations = [];
        if (!Directory.Exists(dir)) return result;
        var errors = new List<string>();
        var tables = data.Sources.Where(s => s.Columns != null).ToList();
        var loaded = new Dictionary<string, List<(Dictionary<string, object> Row, List<Lookup> Lookups, Dictionary<string, object?>? N2N)>>(StringComparer.Ordinal);

        var files = Directory.EnumerateFiles(dir)
            .Where(f => Path.GetExtension(f).ToLowerInvariant() is ".yaml" or ".yml" or ".csv" && !Path.GetFileName(f).StartsWith('_'))
            .Order(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var at = Path.GetRelativePath(appDir, file).Replace('\\', '/');
            string table;
            List<RawRecord> records;
            try { (table, records) = Path.GetExtension(file).Equals(".csv", StringComparison.OrdinalIgnoreCase) ? ReadCsv(file, at) : ReadYaml(file, at); }
            catch (Exception e) when (e is InvalidDataException or YamlException)
            {
                errors.Add($"{at} : {e.Message}");
                continue;
            }
            var source = tables.FirstOrDefault(s => Same(s.Name, table) || Same(s.LogicalName, table) || Same(s.EntitySet, table));
            if (source == null)
            {
                errors.Add(T($"{at} : table {table} absente de l'app (tables : {(tables.Count > 0 ? string.Join(", ", tables.Select(s => s.Name)) : T($"aucune"))})"));
                continue;
            }
            if (!loaded.TryGetValue(source.Name, out var rows)) loaded[source.Name] = rows = [];
            foreach (var record in records)
            {
                var row = new Dictionary<string, object>(StringComparer.Ordinal);
                var lookups = new List<Lookup>();
                if (record.Id != null)
                {
                    if (source.Tabular != null && double.TryParse(record.Id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)) row[source.PrimaryKey!] = number;
                    else if (source.Tabular == null && System.Guid.TryParse(record.Id, out var id) && Guid().IsMatch(record.Id)) row[source.PrimaryKey!] = id;
                    else errors.Add(source.Tabular != null ? T($"{record.Where} : {source.PrimaryKey} : nombre attendu") : T($"{record.Where} : {source.PrimaryKey} : GUID attendu"));
                }
                foreach (var (key, raw) in record.Values)
                {
                    void Fail(string message) => errors.Add($"{record.Where} : {key} : {message}");
                    if (FindColumn(source, key) is not { } column) { Fail(T($"colonne inconnue de {source.Name}")); continue; }
                    if (raw == null) { row.Remove(column.Name); continue; }
                    if (column.Type == ColumnType.Lookup) { lookups.Add(new Lookup(column, raw, $"{record.Where} : {key}")); continue; }
                    if (Convert(column, raw, data, Fail) is { } value) row[column.Name] = value;
                }
                if (source is { PrimaryKey: { } primary, Tabular: null }) row.TryAdd(primary, System.Guid.NewGuid());
                rows.Add((row, lookups, record.ManyToMany));
            }
        }

        // Clé d'une ligne de liste sans ID : numéro suivant, dans l'ordre des fichiers
        foreach (var (name, rows) in loaded)
            if (tables.First(s => s.Name == name) is { PrimaryKey: { } key, Tabular: not null })
            {
                var next = rows.Select(r => r.Row.GetValueOrDefault(key)).OfType<double>().DefaultIfEmpty().Max();
                foreach (var (row, _, _) in rows) row.TryAdd(key, ++next);
            }

        // Lookups : résolus une fois toutes les lignes lues (cible dans un autre fichier ou plus loin dans le même)
        foreach (var (row, lookups, _) in loaded.Values.SelectMany(r => r))
            foreach (var (column, reference, where) in lookups)
            {
                var target = column.Targets is [var t] ? tables.FirstOrDefault(s => Same(s.LogicalName, t)) : null;
                if (target == null)
                {
                    errors.Add(T($"{where} : table visée ({string.Join(", ", column.Targets ?? [])}) absente de l'app ou lookup polymorphe"));
                    continue;
                }
                var matches = (loaded.GetValueOrDefault(target.Name) ?? []).Select(r => r.Row).Where(r => Matches(r, reference, target)).ToList();
                if (matches.Count != 1)
                {
                    errors.Add(Unmatched(where, matches.Count, target.Name, Describe(reference)));
                    continue;
                }
                row[column.Name] = matches[0][target.PrimaryKey!];
            }

        // Associations N-N (ManyToMany) : résolues une fois les lignes lues, comme les lookups. La relation est désignée par le nom de
        // la colonne de relation (propriété de navigation, = nom de schéma d'une relation personnalisée), par la table d'intersection,
        // ou par la table de l'autre côté (nom logique, s'il n'y a qu'une relation vers elle). Les lignes associées se désignent comme
        // un lookup ; la paire est rangée sous sa forme canonique (Entity1, Entity2) dans le suivi des associations.
        var assoc = new List<SeedAssociation>();
        foreach (var (name, rows) in loaded)
        {
            var selfTable = tables.First(s => s.Name == name);
            foreach (var (row, _, many) in rows)
                foreach (var (relation, refs) in many ?? [])
                {
                    var where = $"{name} : ManyToMany : {relation}";
                    if (NtoNOf(selfTable, relation, errors) is not { } column) continue;
                    if (row.GetValueOrDefault(selfTable.PrimaryKey!) is not Guid self) { errors.Add(T($"{where} : {name} sans clé")); continue; }
                    var target = tables.FirstOrDefault(s => Same(s.LogicalName, column.Targets![0]));
                    if (target == null) { errors.Add(T($"{where} : table visée ({column.Targets![0]}) absente de l'app")); continue; }
                    foreach (var reference in refs as List<object?> ?? [refs])
                    {
                        if (reference == null) continue;
                        var matches = (loaded.GetValueOrDefault(target.Name) ?? []).Select(r => r.Row).Where(r => Matches(r, reference, target)).ToList();
                        if (matches.Count != 1)
                        {
                            errors.Add(Unmatched(where, matches.Count, target.Name, Describe(reference)));
                            continue;
                        }
                        if (matches[0].GetValueOrDefault(target.PrimaryKey!) is not Guid other)
                        {
                            errors.Add(T($"{where} : {target.Name} sans clé"));
                            continue;
                        }
                        var (one, two) = column.NtoN!.ThisIsEntity1 ? (self, other) : (other, self);
                        assoc.Add(new SeedAssociation(column.NtoN.Intersect, one, two));
                    }
                }
        }

        if (errors.Count > 0) throw new InvalidDataException(T($"Données de test invalides :\n{string.Join("\n", errors.Select(e => $"  {e}"))}"));
        foreach (var (name, rows) in loaded) result[name] = rows.Select(r => (IReadOnlyDictionary<string, object>)r.Row).ToList();
        associations = assoc;
        return result;
    }

    // Référence à une ligne qui en désigne plusieurs ou aucune
    static string Unmatched(string where, int count, string table, string reference) => count > 0
        ? T($"{where} : plusieurs lignes de {table} pour {reference}")
        : T($"{where} : aucune ligne de {table} pour {reference}");

    static string Unprefixed(string name) => name[(name.IndexOf('_') + 1)..];

    // Colonne de relation N-N d'une table : désignée par le nom de la colonne (navigation, schéma, intersection, avec ou sans
    // préfixe), ou par le nom logique de la table de l'autre côté (s'il n'y a qu'une relation vers elle) ; null avec erreur si ambiguë
    static Column? NtoNOf(DataSource source, string name, List<string> errors)
    {
        var columns = source.Columns!.Where(c => c.Type == ColumnType.ManyToMany && c.NtoN != null).ToList();
        Column? Match(string value) => columns.FirstOrDefault(c =>
            Same(c.Name, value) || Same(c.NtoN!.Intersect, value) || Same(Unprefixed(c.Name), value) || Same(Unprefixed(c.NtoN!.Intersect), value));
        if (Match(name) is { } byName) return byName;
        var byTable = columns.Where(c => Same(c.Targets![0], name)).ToList();
        if (byTable.Count == 1) return byTable[0];
        errors.Add($"{source.Name} : ManyToMany : {name} : "
            + (byTable.Count > 1 ? T($"plusieurs relations N-N vers {name} ({string.Join(", ", byTable.Select(c => c.Name))}) : donner son nom")
            : T($"aucune relation N-N de {source.Name} ({(columns.Count > 0 ? string.Join(", ", columns.Select(c => c.Name)) : T($"aucune"))})")));
        return null;
    }

    static Column? FindColumn(DataSource source, string key) =>
        source.Columns!.FirstOrDefault(c => c.Names.Any(n => Same(n, key)))
        ?? source.Columns!.FirstOrDefault(c => c.Type != ColumnType.Relation &&new[] { c.Name, c.Logical }.Any(n => n != null && n.Contains('_') && Same(Unprefixed(n), key)));

    static bool Matches(Dictionary<string, object> row, object reference, DataSource target)
    {
        if (reference is Dictionary<string, object?> keys)
            return keys.All(k => Text(row.GetValueOrDefault(FindColumn(target, k.Key)?.Name ?? k.Key)) == Text(k.Value));
        var text = Text(reference);
        return Guid().IsMatch(text)
            ? Same(Text(row.GetValueOrDefault(target.PrimaryKey ?? "")), text)
            : target.PrimaryName != null && Text(row.GetValueOrDefault(target.PrimaryName)) == text;
    }

    static string Text(object? value) => value switch
    {
        null => "",
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };

    static string Describe(object reference) =>
        reference is Dictionary<string, object?> keys ? $"{{ {string.Join(", ", keys.Select(k => $"{k.Key}: {Text(k.Value)}"))} }}" : Text(reference);

    // Valeur brute → valeur du type de la colonne ; null (avec erreur) si invalide
    // Champs d'un record : { champ: valeur }, ou sa valeur (Value) seule
    static Dictionary<string, object>? Fields(Column column, object? raw, AppData data, Action<string> fail)
    {
        var fields = raw as Dictionary<string, object?> ?? (column.Fields!.Any(f => f.Name == "Value") ? new() { ["Value"] = raw } : null);
        if (fields == null)
        {
            fail(T($"{{ champ: valeur }} attendu"));
            return null;
        }
        var result = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var (name, value) in fields)
        {
            if (column.Fields!.FirstOrDefault(f => Same(f.Name, name)) is not { } field) fail(T($"champ {name} inconnu ({string.Join(", ", column.Fields!.Select(f => f.Name))})"));
            else if (value != null && Convert(field, value, data, fail) is { } converted) result[field.Name] = converted;
        }
        return result;
    }

    static object? Convert(Column column, object raw, AppData data, Action<string> fail)
    {
        var text = raw as string ?? "";
        switch (column.Type)
        {
            case ColumnType.Text when raw is string:
                return text;
            case ColumnType.Number when double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n):
                return n;
            case ColumnType.Number:
                fail(T($"nombre attendu ({Text(raw)})"));
                return null;
            case ColumnType.Boolean when bool.TryParse(text, out var b):
                return b;
            case ColumnType.Boolean:
                fail(T($"booléen attendu ({Text(raw)})"));
                return null;
            // Date-heure sans fuseau (SQL Server) : telle quelle
            case ColumnType.DateTime when column.Unzoned && DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local):
                return local;
            case ColumnType.Date or ColumnType.DateTime when DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var d):
                return column.Type == ColumnType.Date ? d.Date : d;
            case ColumnType.Date or ColumnType.DateTime:
                fail(T($"date attendue ({Text(raw)})"));
                return null;
            case ColumnType.Guid when Guid().IsMatch(text):
                return System.Guid.Parse(text);
            case ColumnType.Guid:
                fail(T($"GUID attendu ({Text(raw)})"));
                return null;
            // Image : URL, data URI ou nom de média (le runtime en fait le record {Full, Value})
            case ColumnType.Image when raw is string:
                return text;
            case ColumnType.Image:
                fail(T($"image attendue (URL, data URI)"));
                return null;
            case ColumnType.Choice:
                return Option(column, raw, data, fail);
            case ColumnType.Choices:
                var values = raw is List<object?> list ? list : text.Split(';').Select(v => v.Trim()).Where(v => v != "").Cast<object?>().ToList();
                var labels = values.Select(v => Option(column, v, data, fail)).ToList();
                return labels.All(l => l != null) ? labels.Cast<string>().ToList() : null;
            case ColumnType.Text:
                fail(T($"texte attendu"));
                return null;
            // Record : { champ: valeur }, ou sa valeur (Value) seule ; Table : liste de records
            case ColumnType.Record when column.Fields != null:
                return Fields(column, raw, data, fail);
            case ColumnType.Table when column.Fields != null:
                var rows = (raw as List<object?> ?? [raw]).Select(r => Fields(column, r, data, fail)).ToList();
                return rows.All(r => r != null) ? rows.Cast<IReadOnlyDictionary<string, object>>().ToList() : null;
        }
        fail(T($"colonne de type {column.Type} non prise en charge dans les données de test"));
        return null;
    }

    // Choix : libellé ou valeur Dataverse ; Oui/Non : aussi true / false
    static string? Option(Column column, object? raw, AppData data, Action<string> fail)
    {
        var mapping = column.OptionSet != null ? data.OptionValues.GetValueOrDefault(column.OptionSet) : null;
        mapping ??= new Dictionary<string, string>();
        var text = Text(raw);
        var label = mapping.Values.FirstOrDefault(l => l == text) ?? mapping.Values.FirstOrDefault(l => Same(l, text)) ?? mapping.GetValueOrDefault(text)
            ?? (bool.TryParse(text, out var b) && column.OptionSet != null && data.BooleanOptionSets.Contains(column.OptionSet) ? mapping.GetValueOrDefault(b ? "1" : "0") : null);
        if (label == null) fail(T($"choix inconnu « {text} » ({string.Join(", ", mapping.Values)})"));
        return label;
    }

    // ---- Formats ----

    // YAML : Table (facultatif), Records ; Id fixe la clé primaire ; ManyToMany donne les associations N-N (par relation)
    static (string Table, List<RawRecord> Records) ReadYaml(string file, string at)
    {
        var stream = new YamlStream();
        using (var reader = new StreamReader(file)) stream.Load(reader);
        var root = stream.Documents.FirstOrDefault()?.RootNode as YamlMappingNode;
        var table = root?.Children.TryGetValue(new YamlScalarNode("Table"), out var t) == true && t is YamlScalarNode { Value: { } name } ? name
            : Path.GetFileNameWithoutExtension(file);
        var records = new List<RawRecord>();
        if (root?.Children.TryGetValue(new YamlScalarNode("Records"), out var r) != true) return (table, records);
        if (r is not YamlSequenceNode seq) throw new InvalidDataException(T($"Records : liste attendue"));
        foreach (var item in seq.Children)
        {
            var where = $"{at}:{item.Start.Line}";
            if (item is not YamlMappingNode map) throw new InvalidDataException(T($"ligne {item.Start.Line} : enregistrement attendu (colonne: valeur)"));
            string? id = null;
            Dictionary<string, object?>? manyToMany = null;
            var values = new List<(string, object?)>();
            foreach (var (k, v) in map.Children)
            {
                var key = ((YamlScalarNode)k).Value ?? "";
                if (key == "Id") id = Value(v) as string;
                else if (key == "ManyToMany") manyToMany = Value(v) as Dictionary<string, object?> ?? throw new InvalidDataException(T($"ligne {v.Start.Line} : ManyToMany : {{ relation: [lignes] }} attendu"));
                else values.Add((key, Value(v)));
            }
            records.Add(new RawRecord(id, values, where, manyToMany));
        }
        return (table, records);
    }

    static object? Value(YamlNode node) => node switch
    {
        YamlScalarNode { Style: ScalarStyle.Plain, Value: "null" or "~" or "" } => null,
        YamlScalarNode s => s.Value,
        YamlSequenceNode seq => seq.Children.Select(Value).ToList(),
        YamlMappingNode map => map.Children.ToDictionary(p => ((YamlScalarNode)p.Key).Value ?? "", p => Value(p.Value)),
        _ => null,
    };

    // CSV (import et export natifs du maker) : table = nom du fichier, en-tête = noms des colonnes ; séparateur , ou ; (détecté
    // sur l'en-tête), cellules entre guillemets ou non, UTF-8 avec ou sans BOM. Cellule vide : colonne absente ; « null » : vide
    static (string Table, List<RawRecord> Records) ReadCsv(string file, string at)
    {
        var text = File.ReadAllText(file, Encoding.UTF8);
        var firstLine = text.Split('\n')[0];
        var separator = firstLine.Count(c => c == ';') > firstLine.Count(c => c == ',') ? ';' : ',';
        var rows = ParseCsv(text, separator);
        var records = new List<RawRecord>();
        if (rows.Count == 0) return (Path.GetFileNameWithoutExtension(file), records);
        var names = rows[0].Cells.Select(c => c.Trim()).ToList();
        foreach (var (line, cells) in rows.Skip(1))
        {
            var values = names.Select((n, i) => (n, Cell: i < cells.Count ? cells[i] : ""))
                .Where(c => c.Cell != "").Select(c => (c.n, c.Cell == "null" ? null : (object?)c.Cell)).ToList();
            records.Add(new RawRecord(null, values, $"{at}:{line}"));
        }
        return (Path.GetFileNameWithoutExtension(file), records);
    }

    // Lignes non vides (numéro de ligne, cellules) ; guillemets doublés dans une cellule entre guillemets
    static List<(int Line, List<string> Cells)> ParseCsv(string text, char separator)
    {
        var rows = new List<(int, List<string>)>();
        var cells = new List<string>();
        var cell = new StringBuilder();
        var (line, start, quoted) = (1, 1, false);
        void EndRow()
        {
            cells.Add(cell.ToString());
            cell.Clear();
            if (cells.Count > 1 || cells[0] != "") rows.Add((start, cells));
            cells = [];
        }
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else
                {
                    if (c == '\n') line++;
                    cell.Append(c);
                }
            }
            else if (c == '"') quoted = true;
            else if (c == separator) { cells.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n') { EndRow(); start = ++line; }
            else if (c != '\r' && c != '﻿') cell.Append(c);
        }
        EndRow();
        return rows;
    }
}
