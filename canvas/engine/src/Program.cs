// pp-canvas-runtime test <dossier de l'app> [--junit <fichier>] [--env <url> | --dataverse <url>] [--libraries <dossier>] : joue les
// tests Test Studio (tests/*.yaml) de la canvas app sur le runtime. --junit : écrit aussi le rapport JUnit
// (Testing/JUnitReport) ; --env : URL Dataverse d'un environnement, où les tables Dataverse (Data/Dataverse) et les tables des
// connecteurs tabulaires (Data/TabularStore) sont lues et les connecteurs appelés (Data/ConnectorClient), au lieu des données de
// test et des réponses simulées ; --dataverse : URL Dataverse (environnement, ou Dataworld en local) où seules les tables
// Dataverse sont lues ; --libraries : dossier des bibliothèques de composants, <dossier de l'app>/../../libraries par défaut.
// Code de sortie : 0 si tous les cas réussissent, 1 si un cas échoue, 2 en cas d'erreur d'utilisation ou de chargement.
// pp-canvas-runtime dev [<dossier de l'app>] [--port <n>] [--front-port <n>] [--env <url> | --dataverse <url>] [--libraries <dossier>] :
// runtime de dev (Hosting/DevServer), une UI par WebSocket. Sans dossier, la page sert un accueil où l'on ouvre une app par
// son chemin (Hosting/AppRegistry) ; avec un dossier, l'app est ouverte au démarrage et la page l'affiche directement. Les
// options de données valent pour toute app ouverte par ce processus. --front-port : port d'un front de développement (Vite)
// admis comme origine.
// pp-canvas-runtime --version : la version.
// Sans argument (double-clic sur l'exe) : dev — port suivant si celui demandé est pris (DevServer.FreePort), navigateur
// ouvert sur la page.
using System.Text;
using Azure.Identity;
using PpCanvas;
using PpCanvas.Hosting;
using PpCanvas.Testing;

Console.OutputEncoding = Encoding.UTF8;
// Catalogue hôte : les textes de l'exe s'additionnent à ceux de la lib (i18n/en.json embarqué). La langue du terminal
// (PP_LANG, sinon celle du système) est lue par la lib au premier message : rien à appeler ici.
AddCatalog(typeof(Apps).Assembly.GetManifestResourceStream("i18n/en.json")!);

if (args is ["--version"])
{
    Console.WriteLine(typeof(Apps).Assembly.GetName().Version!.ToString(3));
    return 0;
}

// Aucun argument : dev. Le rappel d'usage sortait sur une fenêtre que le double-clic referme aussitôt.
if (args.Length == 0) args = ["dev"];

if (args is not [("test" or "dev") and var command, .. var tail])
{
    Usage();
    return 2;
}
// Lecture des arguments : un chemin au plus (obligatoire pour test, facultatif pour dev), et des options par paires
// --clé valeur. Le chemin peut suivre une option, d'où la lecture séquentielle plutôt qu'un motif.
string[] known = command == "dev" ? ["--port", "--front-port", "--env", "--dataverse", "--libraries"] : ["--junit", "--env", "--dataverse", "--libraries"];
string? dir = null;
var options = new Dictionary<string, string>(StringComparer.Ordinal);
for (var i = 0; i < tail.Length; i++)
{
    if (tail[i].StartsWith("--", StringComparison.Ordinal))
    {
        if (!known.Contains(tail[i]) || i + 1 == tail.Length) { Usage(); return 2; }
        options[tail[i]] = tail[++i];
    }
    else if (dir == null) dir = tail[i];
    else { Usage(); return 2; }
}
if (command == "test" && dir == null || options.ContainsKey("--env") && options.ContainsKey("--dataverse"))
{
    Console.Error.WriteLine(command == "test" && dir == null ? T($"test : le dossier de l'app est attendu") : T($"--env et --dataverse : l'un ou l'autre"));
    return 2;
}
var appOptions = new AppOptions(options.GetValueOrDefault("--env"), options.GetValueOrDefault("--dataverse"),
    options.GetValueOrDefault("--libraries"));
// Mode direct : toute app ouverte agit avec les droits de l'utilisateur, sans consentement
if ((appOptions.Env ?? appOptions.Dataverse) is { } live) Console.Error.WriteLine(T($"mode direct : écritures réelles sur {live}"));

List<SuiteReport> suites;
try
{
    if (command == "dev")
    {
        if (!int.TryParse(options.GetValueOrDefault("--port", "5180"), out var requested)) throw new InvalidDataException(T($"--port : nombre attendu"));
        // Port demandé déjà pris (autre instance, autre programme) : le suivant libre, plutôt qu'une erreur de bind de Kestrel
        var port = DevServer.FreePort(requested);
        if (port != requested) Log.Warn($"port {requested} occupé, bascule sur {port}");
        int? frontPort = null;
        if (options.TryGetValue("--front-port", out var front))
            frontPort = int.TryParse(front, out var n) ? n : throw new InvalidDataException(T($"--front-port : nombre attendu"));
        // Archives déposées lors des sessions précédentes : purgées avant toute ouverture (un zip d'export y est extrait)
        Upload.Purge();
        var registry = new AppRegistry(appOptions, (id, name) => DevServer.MediaUrl(port, id, name), (id, link) => DevServer.ImageUrl(port, id, link), (id, n) => DevServer.BlobUrl(port, id, n), path => DevServer.SampleUrl(port, path));
        // App donnée sur la ligne de commande : ouverte avant de servir, une erreur de chargement arrête (code 2)
        if (dir != null) await registry.OpenAsync(dir);
        await DevServer.RunAsync(registry, port, frontPort);
        return 0;
    }
    var loaded = await Apps.LoadAsync(dir!, appOptions);
    suites = await new TestRunner(loaded.App, loaded.Tests).RunAsync();
    if (options.TryGetValue("--junit", out var junit)) JUnitReport.Write(suites, junit);
}
catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or HttpRequestException
    or AuthenticationFailedException or System.Text.Json.JsonException or KeyNotFoundException)
{
    Console.Error.WriteLine(e.Message);
    return 2;
}
static void Usage()
{
    Console.Error.WriteLine(T($"Usage : pp-canvas-runtime test <dossier de l'app> [--junit <fichier>] [--env <url> | --dataverse <url>] [--libraries <dossier>]"));
    Console.Error.WriteLine(T($"        pp-canvas-runtime --version"));
    Console.Error.WriteLine(T($"        pp-canvas-runtime dev [<dossier de l'app>] [--port <n>] [--front-port <n>] [--env <url> | --dataverse <url>] [--libraries <dossier>]"));
}
static string Color(string text, int code) => Console.IsOutputRedirected ? text : $"\e[{code}m{text}\e[0m";

foreach (var suite in suites)
{
    Console.WriteLine(suite.Name);
    foreach (var c in suite.Cases)
        Console.WriteLine(c.Status switch
        {
            CaseStatus.Passed => $"  {Color("✓", 32)} {c.Name}",
            CaseStatus.Failed => $"  {Color("✗", 31)} {c.Name}{Color($" — {(c.Step != null ? T($"étape {c.Step} : ") : "")}{c.Message}", 31)}",
            _ => $"  {Color("-", 90)} {c.Name}{Color($" ({c.Message})", 90)}",
        });
    if (suite.Error != null) Console.WriteLine(Color($"  {suite.Error}", 31));
}
var cases = suites.SelectMany(s => s.Cases).ToList();
var failed = cases.Count(c => c.Status == CaseStatus.Failed);
var skipped = cases.Count(c => c.Status == CaseStatus.Skipped);
Console.WriteLine(T($"\n{cases.Count(c => c.Status == CaseStatus.Passed)} réussi(s), {failed} échoué(s){(skipped > 0 ? T($", {skipped} ignoré(s)") : "")}"));
return failed > 0 || suites.Any(s => s.Error != null) ? 1 : 0;
