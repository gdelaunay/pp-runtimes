// Base SQLite : métadonnées des tables (EntityMetadata au format de la Web API, table _dataworld_tables) et une table SQLite par
// table Dataverse (nom logique, colonnes stockées : Schema/Kind). Le fichier reste lisible par tout outil SQLite : comparaisons
// de Dataverse (sans casse ni accents) par une collation et des fonctions enregistrées à l'ouverture, appliquées dans les requêtes.
// Une requête à la fois (Locked).
using System.Globalization;
using System.Text.Json.Nodes;
using Dataworld.Schema;
using Microsoft.Data.Sqlite;

namespace Dataworld.Storage;

sealed class Database : IDisposable
{
    public const string Collation = "DATAVERSE";

    static readonly CompareInfo Compare = CultureInfo.InvariantCulture.CompareInfo;
    const CompareOptions TextOptions = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    readonly SqliteConnection _db;
    readonly SemaphoreSlim _gate = new(1, 1);
    readonly Dictionary<string, Table> _tables = new(StringComparer.Ordinal);
    readonly Dictionary<string, JsonObject> _metadata = new(StringComparer.Ordinal);
    // Dernier versionnumber attribué, par table (NextVersion)
    readonly Dictionary<string, long> _versions = new(StringComparer.Ordinal);
    // Tables importées depuis l'ouverture (Import)
    readonly HashSet<string> _imported = new(StringComparer.Ordinal);

    Database(SqliteConnection db) => _db = db;

    public IReadOnlyCollection<Table> Tables => _tables.Values;

    public Table? Table(string logicalName) => _tables.GetValueOrDefault(logicalName);

    public Table? TableBySet(string entitySet) => _tables.Values.FirstOrDefault(t => t.EntitySet == entitySet);

    // EntityMetadata d'une table, tel que gardé (EntityDefinitions)
    public JsonObject? Metadata(string logicalName) => _metadata.GetValueOrDefault(logicalName);

    // Relations N-N entre deux tables connues, déclarées par l'une ou l'autre
    public IEnumerable<ManyToMany> ManyToMany => _tables.Values.SelectMany(t => t.ManyToMany)
        .Where(r => _tables.ContainsKey(r.Entity1) && _tables.ContainsKey(r.Entity2)).DistinctBy(r => r.SchemaName);

    // Relation N-N vue d'une table, par sa propriété de navigation
    public ManyToManySide? ManyToManyBy(Table table, string navigation) =>
        ManyToMany.Select(r => r.Side(table.LogicalName, navigation)).FirstOrDefault(s => s != null);

    // Fichier SQLite (créé s'il n'existe pas), ou :memory:
    public static Database Open(string path)
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
        db.Open();
        db.CreateCollation(Collation, (a, b) => Compare.Compare(a, b, TextOptions));
        db.CreateFunction("dv_startswith", (string? text, string prefix) => text != null && Compare.IsPrefix(text, prefix, TextOptions));
        db.CreateFunction("dv_endswith", (string? text, string suffix) => text != null && Compare.IsSuffix(text, suffix, TextOptions));
        db.CreateFunction("dv_contains", (string? text, string part) => text != null && Compare.IndexOf(text, part, TextOptions) >= 0);
        var database = new Database(db);
        database.Execute("CREATE TABLE IF NOT EXISTS _dataworld_tables (logical_name TEXT PRIMARY KEY, metadata TEXT NOT NULL)");
        database.Load();
        database.OpenAnnotation();
        return database;
    }

    void Load()
    {
        using var command = Command("SELECT metadata FROM _dataworld_tables");
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var meta = (JsonObject)JsonNode.Parse(reader.GetString(0))!;
            var table = Schema.Metadata.Parse(meta);
            _tables[table.LogicalName] = table;
            _metadata[table.LogicalName] = meta;
        }
    }

    // Table intégrée annotation (Schema/Annotation) : ses regards vers les tables connues sont rafraîchis à chaque import
    void OpenAnnotation()
    {
        var table = Schema.Metadata.Parse(Annotation.Metadata([]));
        Execute($"CREATE TABLE IF NOT EXISTS {Quote(Annotation.LogicalName)} ({string.Join(", ", table.Attributes.Select(a =>
            $"{Quote(a.LogicalName)} {Type(a.Kind)}{(a.LogicalName == table.PrimaryId ? " PRIMARY KEY" : "")}"))})");
        RefreshAnnotation();
    }

    void RefreshAnnotation()
    {
        var meta = Annotation.Metadata(_tables.Keys.Where(n => n != Annotation.LogicalName));
        _tables[Annotation.LogicalName] = Schema.Metadata.Parse(meta);
        _metadata[Annotation.LogicalName] = meta;
    }

    // Métadonnées d'une table (EntityMetadata) : ajoutées, ou fusionnées avec celles déjà connues (Schema/Metadata.Merge) ;
    // table SQLite créée ou complétée des colonnes nouvelles ; tables d'intersection des relations N-N désormais complètes.
    // Métadonnées lues du fichier et pas encore importées par ce lancement : périmées, une colonne dont le type a changé est
    // recréée (ses valeurs sont perdues) ; entre deux apps d'un même lancement, un type différent est refusé.
    public void Import(JsonObject meta)
    {
        var logical = Schema.Metadata.Str(meta["LogicalName"]) ?? throw new InvalidDataException(T($"EntityMetadata sans LogicalName"));
        var stale = _imported.Add(logical);
        var merged = _metadata.TryGetValue(logical, out var known) ? Schema.Metadata.Merge(known, meta, replace: stale) : meta;
        var table = Schema.Metadata.Parse(merged);
        var previous = _tables.GetValueOrDefault(logical);
        Transaction(() =>
        {
            Execute("INSERT OR REPLACE INTO _dataworld_tables (logical_name, metadata) VALUES ($name, $meta)", ("$name", logical), ("$meta", merged.ToJsonString()));
            var existing = Columns(logical);
            if (existing.Count == 0)
            {
                Execute($"CREATE TABLE {Quote(logical)} ({string.Join(", ", table.Attributes.Select(a =>
                    $"{Quote(a.LogicalName)} {Type(a.Kind)}{(a.LogicalName == table.PrimaryId ? " PRIMARY KEY" : "")}"))})");
                return;
            }
            foreach (var a in table.Attributes)
            {
                if (existing.Contains(a.LogicalName))
                {
                    if (previous?.Attribute(a.LogicalName)?.Kind is not { } kind || kind == a.Kind) continue;
                    Execute($"ALTER TABLE {Quote(logical)} DROP COLUMN {Quote(a.LogicalName)}");
                    Console.Error.WriteLine(T($"{logical}.{a.LogicalName} : type {kind} devenu {a.Kind}, colonne recréée vide"));
                }
                Execute($"ALTER TABLE {Quote(logical)} ADD COLUMN {Quote(a.LogicalName)} {Type(a.Kind)}");
            }
        });
        _tables[logical] = table;
        _metadata[logical] = merged;
        RefreshAnnotation();
        foreach (var r in ManyToMany)
            Execute($"CREATE TABLE IF NOT EXISTS {Quote(r.Intersect)} ({Quote(r.Attribute1)} BLOB NOT NULL, {Quote(r.Attribute2)} BLOB NOT NULL, "
                + $"PRIMARY KEY ({Quote(r.Attribute1)}, {Quote(r.Attribute2)}))");
    }

    HashSet<string> Columns(string table)
    {
        using var command = Command("SELECT name FROM pragma_table_info($table)", ("$table", table));
        using var reader = command.ExecuteReader();
        var columns = new HashSet<string>(StringComparer.Ordinal);
        while (reader.Read()) columns.Add(reader.GetString(0));
        return columns;
    }

    static string Type(Kind kind) => kind switch
    {
        Kind.Integer or Kind.Boolean or Kind.Choice => "INTEGER",
        Kind.Decimal => "REAL",
        Kind.Guid or Kind.Lookup => "BLOB",
        _ => "TEXT",
    };

    public static string Quote(string name) => $"\"{name.Replace("\"", "\"\"")}\"";

    public SqliteCommand Command(string sql, params (string Name, object? Value)[] parameters)
    {
        var command = _db.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    public int Execute(string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = Command(sql, parameters);
        return command.ExecuteNonQuery();
    }

    // Transaction SQL (BEGIN / COMMIT) : les commandes n'ont pas à y être rattachées
    public void Transaction(Action work)
    {
        Execute("BEGIN");
        try
        {
            work();
            Execute("COMMIT");
        }
        catch
        {
            Execute("ROLLBACK");
            throw;
        }
    }

    // Numéro de version suivant d'une table : compteur en mémoire, lu de la table à sa première écriture (une écriture
    // annulée laisse un trou, sans conséquence)
    public long NextVersion(Table table)
    {
        if (!_versions.TryGetValue(table.LogicalName, out var version))
        {
            using var command = Command($"SELECT coalesce(max(versionnumber), 0) FROM {Quote(table.LogicalName)}");
            version = Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        return _versions[table.LogicalName] = version + 1;
    }

    // Aucune ligne dans aucune table
    public bool IsEmpty() => _tables.Keys.All(t =>
    {
        using var command = Command($"SELECT EXISTS (SELECT 1 FROM {Quote(t)})");
        return (long)command.ExecuteScalar()! == 0;
    });

    public async Task<T> Locked<T>(Func<T> work)
    {
        await _gate.WaitAsync();
        try { return work(); }
        finally { _gate.Release(); }
    }

    public void Dispose()
    {
        _db.Dispose();
        _gate.Dispose();
    }
}
