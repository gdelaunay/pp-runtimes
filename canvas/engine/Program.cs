// Moteur des canvas apps. Entrée (stdin) en JSON, modèle d'app produit par loader/model.mjs :
// - { tests: { app, properties, suites } } : tests exécutés sur le runtime (TestRunner.cs) → { suites: [...] } ;
// - modèle seul : vérification des formules (AppChecker.cs) → { diagnostics: [{ rule, start, end, severity, code, message }] }.
// Positions relatives au texte de la formule (sans le '=' initial).
using System.Text;
using System.Text.Json;
using PpFx;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

try
{
    using var input = JsonDocument.Parse(Console.In.ReadToEnd());
    if (input.RootElement.TryGetProperty("tests", out var tests))
    {
        var run = tests.Deserialize<TestRun>(Json.Options) ?? throw new InvalidOperationException("entrée vide");
        Console.Out.Write(JsonSerializer.Serialize(new { suites = await new TestRunner(run).RunAsync() }, Json.Options));
        return 0;
    }
    var diagnostics = new AppChecker(input.RootElement.Deserialize<AppModel>(Json.Options) ?? throw new InvalidOperationException("entrée vide")).Run();
    Console.Out.Write(JsonSerializer.Serialize(new { diagnostics }, Json.Options));
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine(e);
    return 1;
}
