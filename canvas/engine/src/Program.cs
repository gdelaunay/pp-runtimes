// pp-canvas test <dossier de l'app> [--junit <fichier>] : joue les tests Test Studio (tests/*.yaml) de la canvas app sur le
// runtime ; avec --junit, écrit aussi le rapport JUnit (Testing/JUnitReport).
// Code de sortie : 0 si tous les cas réussissent, 1 si un cas échoue, 2 en cas d'erreur d'utilisation ou de chargement.
using System.Text;
using PpCanvas.Loading;
using PpCanvas.Testing;

Console.OutputEncoding = Encoding.UTF8;

var (dir, junit) = args switch
{
    ["test", var d] => (d, null),
    ["test", var d, "--junit", var j] => (d, j),
    _ => (null, (string?)null),
};
if (dir == null)
{
    Console.Error.WriteLine("Usage : pp-canvas test <dossier de l'app> [--junit <fichier>]");
    return 2;
}

List<SuiteReport> suites;
try
{
    var appDir = Path.GetFullPath(dir);
    var app = AppLoader.Load(appDir);
    suites = await new TestRunner(app, TestLoader.Load(appDir, app)).RunAsync();
    if (junit != null) JUnitReport.Write(suites, junit);
}
catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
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
