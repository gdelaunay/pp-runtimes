// Données initiales : <dossier>/*.yaml et *.csv au format de `pp data` (docs/fr/data.md de pp-toolkit), un fichier par table
// (fichiers commençant par « _ » ignorés), toutes les erreurs levées ensemble avant toute écriture. Table : clé Table du YAML,
// sinon nom du fichier (nom logique, nom de schéma avec ou sans préfixe, jeu d'entités, nom d'affichage). Colonne : nom
// logique, nom de schéma ou d'affichage, avec ou sans préfixe d'éditeur ; colonnes non modifiables d'un export (createdon…)
// ignorées. Valeurs : choix par libellé ou valeur, booléen true / false ou libellé, lookup par GUID, nom principal de la ligne
// visée ou { colonne: valeur }, parmi les données lues. Id (YAML) ou colonne <table>id (CSV) : clé primaire. ManyToMany (YAML) :
// associations N-N, par relation (nom de schéma, ou table de l'autre côté), lignes désignées comme un lookup.
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Dataworld.Api;
using Dataworld.Schema;
using Dataworld.Storage;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Dataworld;

static class Seed
{
    // Enregistrement lu : Id, valeurs brutes (texte, null, liste, { colonne: valeur }), emplacement pour les erreurs
    sealed record RawRecord(string? Id, List<(string Key, object? Value)> Values, string Where, Dictionary<string, object?>? ManyToMany = null);

    // Ligne à écrire : valeurs au format du stockage, textes bruts (lookups vers elle), lookups et associations N-N à résoudre
    sealed record Row(Table Table, Dictionary<string, object?> Values, Dictionary<string, string> Texts,
        List<(Relationship Lookup, object Ref, string Where)> Lookups, List<(ManyToManySide Side, object Ref, string Where)> Associations);

    static bool Same(string? a, string? b) => a != null && b != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    static string Unprefixed(string name) => name[(name.IndexOf('_') + 1)..];

    // Nombre de lignes écrites
    public static int Load(Database db, string dir)
    {
        if (!Directory.Exists(dir)) throw new DirectoryNotFoundException(T($"--data : dossier {dir} introuvable"));
        var errors = new List<string>();
        var rows = new List<Row>();
        var files = Directory.EnumerateFiles(dir)
            .Where(f => Path.GetExtension(f).ToLowerInvariant() is ".yaml" or ".yml" or ".csv" && !Path.GetFileName(f).StartsWith('_'))
            .Order(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var at = Path.GetFileName(file);
            string name;
            List<RawRecord> records;
            try { (name, records) = Path.GetExtension(file).Equals(".csv", StringComparison.OrdinalIgnoreCase) ? ReadCsv(file, at) : ReadYaml(file, at); }
            catch (Exception e) when (e is InvalidDataException or YamlException)
            {
                errors.Add($"{at} : {e.Message}");
                continue;
            }
            var table = FindTable(db, name);
            if (table == null)
            {
                errors.Add(T($"{at} : table {name} inconnue (tables : {string.Join(", ", db.Tables.Select(t => t.LogicalName))})"));
                continue;
            }
            foreach (var record in records)
                rows.Add(Read(db, table, record, errors));
        }

        // Lookups : résolus une fois toutes les lignes lues (cible dans un autre fichier ou plus loin dans le même)
        foreach (var row in rows)
            foreach (var (lookup, reference, where) in row.Lookups)
            {
                var targets = rows.Where(r => r.Table.LogicalName == lookup.Target && Matches(r, reference)).ToList();
                if (Guid.TryParse(reference as string, out var id) && targets.Count == 0 && db.Table(lookup.Target) == null)
                {
                    row.Values[lookup.Attribute] = Values.Guid(id);
                    continue;
                }
                if (targets.Count != 1)
                {
                    errors.Add(Unmatched(where, targets.Count, lookup.Target, Describe(reference)));
                    continue;
                }
                row.Values[lookup.Attribute] = targets[0].Values[targets[0].Table.PrimaryId];
            }
        var associations = new HashSet<(string Intersect, string A, string B, Guid Id, Guid Other)>();
        foreach (var row in rows)
            foreach (var (side, reference, where) in row.Associations)
            {
                var targets = rows.Where(r => r.Table.LogicalName == side.Other && Matches(r, reference)).ToList();
                if (targets.Count != 1)
                    errors.Add(Unmatched(where, targets.Count, side.Other, Describe(reference)));
                else
                    associations.Add((side.Relationship.Intersect, side.Attribute, side.OtherAttribute,
                        new Guid((byte[])row.Values[row.Table.PrimaryId]!), new Guid((byte[])targets[0].Values[targets[0].Table.PrimaryId]!)));
            }

        if (errors.Count > 0) throw new InvalidDataException(T($"Données initiales invalides :\n{string.Join("\n", errors.Select(e => $"  {e}"))}"));
        var writes = new Writes(db, Platform.User);
        db.Transaction(() =>
        {
            foreach (var row in rows) writes.Insert(row.Table, row.Values);
            foreach (var (intersect, a, b, id, other) in associations)
                db.Execute($"INSERT OR IGNORE INTO {Database.Quote(intersect)} ({Database.Quote(a)}, {Database.Quote(b)}) VALUES ($a, $b)",
                    ("$a", Values.Guid(id)), ("$b", Values.Guid(other)));
        });
        return rows.Count;
    }

    // Référence à une ligne qui en désigne plusieurs ou aucune
    static string Unmatched(string where, int count, string table, string reference) => count > 0
        ? T($"{where} : plusieurs lignes de {table} pour {reference}")
        : T($"{where} : aucune ligne de {table} pour {reference}");

    static Table? FindTable(Database db, string name) => db.Tables.FirstOrDefault(t => Same(t.LogicalName, name) || Same(t.SchemaName, name)
        || Same(Unprefixed(t.SchemaName), name) || Same(t.EntitySet, name) || Same(t.Display, name));

    static Row Read(Database db, Table table, RawRecord record, List<string> errors)
    {
        var row = new Row(table, new(StringComparer.Ordinal), new(StringComparer.Ordinal), [], []);
        foreach (var (name, list) in record.ManyToMany ?? [])
        {
            if (ManyToManySide(db, table, name, out var error) is not { } side)
            {
                errors.Add($"{record.Where} : ManyToMany : {name} : {error}");
                continue;
            }
            foreach (var reference in list as List<object?> ?? [list])
                if (reference != null) row.Associations.Add((side, reference, $"{record.Where} : ManyToMany : {name}"));
        }
        var id = record.Id;
        foreach (var (key, raw) in record.Values)
        {
            void Fail(string message) => errors.Add($"{record.Where} : {key} : {message}");
            var attribute = Column(table, key);
            if (attribute == null) { Fail(T($"colonne inconnue de {table.LogicalName}")); continue; }
            if (attribute.LogicalName == table.PrimaryId) { id = Text(raw); continue; }
            if (attribute.Computed || !attribute.ValidForCreate || raw == null && attribute.Kind == Kind.Lookup) continue;
            if (attribute.Kind == Kind.Lookup)
            {
                if (table.Lookups.FirstOrDefault(l => l.Attribute == attribute.LogicalName) is not { } lookup) Fail(T($"lookup sans relation connue"));
                else row.Lookups.Add((lookup, raw!, $"{record.Where} : {key}"));
                continue;
            }
            if (raw != null) row.Texts[attribute.LogicalName] = Text(raw);
            try { row.Values[attribute.LogicalName] = raw == null ? null : Values.FromJson(table, attribute, Json(attribute, raw)); }
            catch (ODataException e) { Fail(e.Message); }
        }
        if (id == null) row.Values[table.PrimaryId] = Values.Guid(Guid.NewGuid());
        else if (Guid.TryParse(id, out var guid)) row.Values[table.PrimaryId] = Values.Guid(guid);
        else errors.Add(T($"{record.Where} : {table.PrimaryId} : GUID attendu ({id})"));
        return row;
    }

    // Relation N-N désignée par son nom de schéma (avec ou sans préfixe) ou par la table de l'autre côté (seule relation vers elle)
    static ManyToManySide? ManyToManySide(Database db, Table table, string name, out string error)
    {
        var sides = db.ManyToMany.Select(r => r.Side(table.LogicalName, null)).OfType<ManyToManySide>().ToList();
        var bySchema = sides.FirstOrDefault(s => Same(s.Relationship.SchemaName, name) || Same(Unprefixed(s.Relationship.SchemaName), name));
        if (bySchema != null) { error = ""; return bySchema; }
        var other = FindTable(db, name);
        var byTable = sides.Where(s => s.Other == other?.LogicalName).ToList();
        error = byTable.Count > 1 ? T($"plusieurs relations N-N vers {other!.LogicalName} ({string.Join(", ", byTable.Select(s => s.Relationship.SchemaName))}) : donner son nom de schéma")
            : T($"aucune relation N-N de {table.LogicalName} ({(sides.Count > 0 ? string.Join(", ", sides.Select(s => s.Relationship.SchemaName)) : T($"aucune"))})");
        return byTable.Count == 1 ? byTable[0] : null;
    }

    static Schema.Attribute? Column(Table table, string key) =>
        table.Attributes.FirstOrDefault(a => Same(a.LogicalName, key) || Same(a.SchemaName, key) || Same(a.Display, key))
        ?? table.Attributes.FirstOrDefault(a => a.LogicalName.Contains('_') && (Same(Unprefixed(a.LogicalName), key) || Same(Unprefixed(a.SchemaName), key)))
        ?? table.Lookups.Where(l => Same(l.Navigation, key) || Same(Unprefixed(l.Navigation), key)).Select(l => table.Attribute(l.Attribute)).FirstOrDefault();

    // Valeur brute → JSON de la Web API (vérifiée ensuite par Values.FromJson)
    static JsonNode? Json(Schema.Attribute a, object raw)
    {
        var text = raw as string ?? "";
        switch (a.Kind)
        {
            case Kind.Integer or Kind.Decimal when double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n):
                return n;
            case Kind.Boolean when bool.TryParse(text, out var b):
                return b;
            case Kind.Boolean:
                return Option(a, text) is { } o ? o == 1 : throw Unknown(a, text);
            case Kind.Choice:
                return Option(a, text) ?? throw Unknown(a, text);
            case Kind.Choices:
                var values = raw is List<object?> list ? list.Select(Text) : text.Split(';').Select(v => v.Trim()).Where(v => v != "");
                return string.Join(",", values.Select(v => Option(a, v) ?? throw Unknown(a, v)));
            case Kind.Date or Kind.DateTime or Kind.Text or Kind.Guid when raw is string:
                return text;
        }
        throw ODataException.BadRequest(T($"valeur invalide ({Text(raw)})"));
    }

    // Choix : libellé (casse ignorée) ou valeur
    static int? Option(Schema.Attribute a, string text) =>
        a.Options?.FirstOrDefault(o => o.Label == text)?.Value ?? a.Options?.FirstOrDefault(o => Same(o.Label, text))?.Value
        ?? (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null);

    static ODataException Unknown(Schema.Attribute a, string text) =>
        ODataException.BadRequest(T($"choix inconnu « {text} » ({string.Join(", ", a.Options?.Select(o => o.Label) ?? [])})"));

    static bool Matches(Row row, object reference)
    {
        if (reference is Dictionary<string, object?> keys)
            return keys.All(k => Column(row.Table, k.Key) is { } c && row.Texts.GetValueOrDefault(c.LogicalName) == Text(k.Value));
        var text = Text(reference);
        return Guid.TryParse(text, out var id)
            ? row.Values[row.Table.PrimaryId] is byte[] key && new Guid(key) == id
            : row.Table.PrimaryName != null && row.Texts.GetValueOrDefault(row.Table.PrimaryName) == text;
    }

    static string Text(object? value) => value switch
    {
        null => "",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };

    static string Describe(object reference) =>
        reference is Dictionary<string, object?> keys ? $"{{ {string.Join(", ", keys.Select(k => $"{k.Key}: {Text(k.Value)}"))} }}" : Text(reference);

    // ---- Formats ----

    // YAML : Table (facultatif), Records ; Id : clé primaire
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
