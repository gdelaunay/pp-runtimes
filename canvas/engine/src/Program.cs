// pp-canvas test <dossier de l'app> [--junit <fichier>] [--env <url> | --dataverse <url>] [--libraries <dossier>] : joue les
// tests Test Studio (tests/*.yaml) de la canvas app sur le runtime. --junit : écrit aussi le rapport JUnit
// (Testing/JUnitReport) ; --env : URL Dataverse d'un environnement, où les tables Dataverse (Data/Dataverse) et les tables des
// connecteurs tabulaires (Data/TabularStore) sont lues et les connecteurs appelés (Data/ConnectorClient), au lieu des données de
// test et des réponses simulées ; --dataverse : URL Dataverse (environnement, ou DataWorld en local) où seules les tables
// Dataverse sont lues ; --libraries : dossier des bibliothèques de composants, <dossier de l'app>/../../libraries par défaut.
// Code de sortie : 0 si tous les cas réussissent, 1 si un cas échoue, 2 en cas d'erreur d'utilisation ou de chargement.
// pp-canvas dev <dossier de l'app> [--port <n>] [--env <url> | --dataverse <url>] [--libraries <dossier>] : runtime de dev
// (Hosting/DevServer), une UI par WebSocket ; données de test (tests/data) et réponses simulées, ou en direct comme pour test.
using System.Text;
using Azure.Identity;
using PpCanvas.Data;
using PpCanvas.Hosting;
using PpCanvas.Loading;
using PpCanvas.Testing;

Console.OutputEncoding = Encoding.UTF8;

string[] known = args is ["dev", ..] ? ["--port", "--env", "--dataverse", "--libraries"] : ["--junit", "--env", "--dataverse", "--libraries"];
if (args is not [("test" or "dev") and var command, var dir, .. var rest] || rest.Length % 2 != 0
    || rest.Where((_, i) => i % 2 == 0).Any(o => !known.Contains(o)))
{
    Console.Error.WriteLine("Usage : pp-canvas test <dossier de l'app> [--junit <fichier>] [--env <url> | --dataverse <url>] [--libraries <dossier>]");
    Console.Error.WriteLine("        pp-canvas dev <dossier de l'app> [--port <n>] [--env <url> | --dataverse <url>] [--libraries <dossier>]");
    return 2;
}
var options = rest.Chunk(2).ToDictionary(o => o[0], o => o[1]);
if (options.ContainsKey("--env") && options.ContainsKey("--dataverse"))
{
    Console.Error.WriteLine("--env et --dataverse : l'un ou l'autre");
    return 2;
}

List<SuiteReport> suites;
try
{
    var appDir = Path.GetFullPath(dir);
    var app = AppLoader.Load(appDir, options.TryGetValue("--libraries", out var libs) ? Path.GetFullPath(libs) : null);
    var tests = TestLoader.Load(appDir, app);
    if (options.TryGetValue("--dataverse", out var tables))
    {
        if (!Uri.TryCreate(tables, UriKind.Absolute, out var uri)) throw new InvalidDataException($"--dataverse : URL attendue ({tables})");
        var dataverse = new Dataverse(uri, app.Data);
        tests = tests with { Context = tests.Context with { Store = source => source.Tabular == null ? dataverse.Store(source) : null } };
    }
    if (options.TryGetValue("--env", out var url))
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) throw new InvalidDataException($"--env : URL attendue ({url})");
        var credential = new DefaultAzureCredential();
        var dataverse = new Dataverse(uri, app.Data, credential);
        var connections = app.Data.Connectors.Count > 0 || app.Data.Sources.Any(s => s.Tabular != null)
            ? new Connections(await dataverse.EnvironmentIdAsync(), credential) : null;
        tests = tests with
        {
            Context = tests.Context with
            {
                Store = source => source.Tabular != null ? new TabularStore(connections!, source) : dataverse.Store(source),
                Connectors = connections != null ? new ConnectorClient(connections) : tests.Context.Connectors,
            },
        };
    }
    if (command == "dev")
    {
        if (!int.TryParse(options.GetValueOrDefault("--port", "5180"), out var port)) throw new InvalidDataException("--port : nombre attendu");
        await DevServer.RunAsync(app, tests.Context, port);
        return 0;
    }
    suites = await new TestRunner(app, tests).RunAsync();
    if (options.TryGetValue("--junit", out var junit)) JUnitReport.Write(suites, junit);
}
catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or HttpRequestException or AuthenticationFailedException)
{
    Console.Error.WriteLine(e.Message);
    return 2;
}
static string Color(string text, int code) => Console.IsOutputRedirected ? text : $"\e[{code}m{text}\e[0m";

foreach (var suite in suites)
{
    Console.WriteLine(suite.Name);
    foreach (var c in suite.Cases)
        Console.WriteLine(c.Status switch
        {
            CaseStatus.Passed => $"  {Color("✓", 32)} {c.Name}",
            CaseStatus.Failed => $"  {Color("✗", 31)} {c.Name}{Color($" — {(c.Step != null ? $"étape {c.Step} : " : "")}{c.Message}", 31)}",
            _ => $"  {Color("-", 90)} {c.Name}{Color($" ({c.Message})", 90)}",
        });
    if (suite.Error != null) Console.WriteLine(Color($"  {suite.Error}", 31));
}
var cases = suites.SelectMany(s => s.Cases).ToList();
var failed = cases.Count(c => c.Status == CaseStatus.Failed);
var skipped = cases.Count(c => c.Status == CaseStatus.Skipped);
Console.WriteLine($"\n{cases.Count(c => c.Status == CaseStatus.Passed)} réussi(s), {failed} échoué(s){(skipped > 0 ? $", {skipped} ignoré(s)" : "")}");
return failed > 0 || suites.Any(s => s.Error != null) ? 1 : 0;
