// dataworld serve <app.msapr | dossier>… [--db <fichier>] [--data <dossier>] [--port <n>] : tables Dataverse des apps (schéma
// lu dans leur .msapr, ajouté à celui de la base), servies par la Web API (Api/WebApi) sur http://localhost:<port>/api/data/v9.2/.
// --db : fichier SQLite (défaut : dataworld.db ; :memory: : base non conservée) ; --data : données initiales au format de
// pp data (Seed), chargées si la base est vide ; --port : défaut 5555. dataworld --version : la version.
using System.Text;
using Dataworld;
using Dataworld.Schema;
using Dataworld.Storage;

Console.OutputEncoding = Encoding.UTF8;
UseTerminalLanguage();

if (args is ["--version"])
{
    Console.WriteLine(typeof(Server).Assembly.GetName().Version!.ToString(3));
    return 0;
}

string[] known = ["--db", "--data", "--port"];
var paths = args.Skip(1).TakeWhile(a => !a.StartsWith("--", StringComparison.Ordinal)).ToList();
var rest = args.Skip(1 + paths.Count).ToArray();
if (args.FirstOrDefault() != "serve" || paths.Count == 0 || rest.Length % 2 != 0 || rest.Where((_, i) => i % 2 == 0).Any(o => !known.Contains(o)))
{
    Console.Error.WriteLine(T($"Usage : dataworld serve <app.msapr | dossier>… [--db <fichier>] [--data <dossier>] [--port <n>]"));
    return 2;
}
var options = rest.Chunk(2).ToDictionary(o => o[0], o => o[1]);
if (!int.TryParse(options.GetValueOrDefault("--port", "5555"), out var port))
{
    Console.Error.WriteLine(T($"--port : nombre attendu"));
    return 2;
}

Database db;
try
{
    db = Database.Open(options.GetValueOrDefault("--db", "dataworld.db"));
    foreach (var file in paths.SelectMany(Msapr.Files))
        foreach (var table in Msapr.Tables(file))
            db.Import(table);
    if (db.Tables.All(t => t.LogicalName == Annotation.LogicalName)) throw new InvalidDataException(T($"Aucune table Dataverse dans les .msapr donnés"));
    if (options.TryGetValue("--data", out var data))
    {
        if (db.IsEmpty()) Console.WriteLine(T($"Données initiales : {Seed.Load(db, data)} ligne(s)"));
        else Console.WriteLine(T($"Données initiales ignorées : la base contient déjà des lignes"));
    }
}
catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or Microsoft.Data.Sqlite.SqliteException)
{
    Console.Error.WriteLine(e.Message);
    return 2;
}

using (db)
{
    var app = Server.Create(db, web => web.UseUrls($"http://localhost:{port}"));
    Console.WriteLine($"Dataworld : http://localhost:{port}{Dataworld.Api.WebApi.Root}");
    foreach (var table in db.Tables.OrderBy(t => t.LogicalName, StringComparer.Ordinal))
        Console.WriteLine($"  {table.EntitySet} ({table.Display ?? table.LogicalName})");
    await app.RunAsync();
}
return 0;
