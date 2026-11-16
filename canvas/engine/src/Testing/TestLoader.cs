// Tests Test Studio d'une app : tests/<suite>.yaml (une suite par fichier), tests/_app.yaml (propriétés globales :
// OnTestCaseStart, OnTestCaseComplete, OnTestSuiteComplete), et pour l'exécution locale tests/_runtime.yaml (User(), Param())
// tests/data (TestData) et tests/connectors (ConnectorData). Format : docs/fr/tests.md de pp-toolkit. Sans Id, une suite ou un cas est identifié par son nom.
using PpCanvas.Execution;
using PpCanvas.Loading;
using PpCanvas.Model;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace PpCanvas.Testing;

sealed record AppTests(IReadOnlyDictionary<string, string> Properties, IReadOnlyList<TestSuite> Suites, RunContext Context);
sealed record TestSuite(string Id, string Name, string? Description, IReadOnlyList<TestCase> Cases);
sealed record TestCase(string Id, string Name, string? Description, IReadOnlyList<TestStep> Steps);
sealed record TestStep(string? Description, string Formula);

static class TestLoader
{
    sealed class SuiteFile
    {
        public string? Id { get; set; }
        public string? Suite { get; set; }
        public string? Description { get; set; }
        public List<CaseFile>? Cases { get; set; }
    }

    sealed class CaseFile
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        // Formule seule ou { Description, Formula }
        public List<object>? Steps { get; set; }
    }

    static readonly IDeserializer Yaml = new DeserializerBuilder().IgnoreUnmatchedProperties().Build();
    static readonly string[] UserFields = ["FullName", "Email", "Image", "EntraObjectId"];

    public static AppTests Load(string appDir, CanvasApp app)
    {
        var dir = Path.Combine(appDir, "tests");
        if (!Directory.Exists(dir)) return new AppTests(new Dictionary<string, string>(), [], RunContext.Empty);
        var appFile = Path.Combine(dir, "_app.yaml");
        var runtimeFile = Path.Combine(dir, "_runtime.yaml");
        var properties = File.Exists(appFile) ? Read<Dictionary<string, string>?>(appFile) : null;
        var suites = Directory.EnumerateFiles(dir, "*.yaml").Where(f => f != appFile && f != runtimeFile).Order(StringComparer.Ordinal).Select(Suite).ToList();
        var (user, parameters) = File.Exists(runtimeFile) ? Runtime(runtimeFile) : ([], []);
        var data = TestData.Load(appDir, app.Data, out var associations);
        return new AppTests(properties ?? [], suites,
            new RunContext(data, user, parameters, Connectors: ConnectorData.Load(appDir, app.Data), Associations: associations));
    }

    // _runtime.yaml : User (FullName, Email, Image, EntraObjectId) et Params (nom: valeur), valeurs simples
    static (Dictionary<string, string> User, Dictionary<string, string> Params) Runtime(string file)
    {
        static InvalidDataException Invalid(string message) => new($"tests/_runtime.yaml : {message}");
        var data = Read<Dictionary<string, object?>?>(file) ?? [];
        var unknown = data.Keys.Except(["User", "Params"]).ToList();
        if (unknown.Count > 0) throw Invalid(T($"clé(s) inconnue(s) {string.Join(", ", unknown)} (User, Params)"));
        Dictionary<string, string> Map(string key)
        {
            if (data.GetValueOrDefault(key) is not { } value) return [];
            if (value is not Dictionary<object, object?> map) throw Invalid(T($"{key} : clés et valeurs attendues"));
            return map.ToDictionary(p => p.Key.ToString()!, p => p.Value as string ?? throw Invalid(T($"{key}.{p.Key} : valeur simple attendue")));
        }
        var user = Map("User");
        var extra = user.Keys.Except(UserFields).ToList();
        if (extra.Count > 0) throw Invalid(T($"User : champ(s) inconnu(s) {string.Join(", ", extra)} ({string.Join(", ", UserFields)})"));
        return (user, Map("Params"));
    }

    static TestSuite Suite(string file)
    {
        var s = Read<SuiteFile?>(file);
        if (s?.Suite == null) throw new InvalidDataException(T($"tests/{Path.GetFileName(file)} : Suite attendu"));
        var cases = (s.Cases ?? []).Select(c => new TestCase(c.Id ?? c.Name ?? "", c.Name ?? "", c.Description,
            (c.Steps ?? []).Select((step, i) => Step(step) ?? throw new InvalidDataException(
                T($"tests/{Path.GetFileName(file)}, cas « {c.Name} », étape {i + 1} : formule attendue (texte, ou Formula), à mettre entre guillemets ou en bloc |- si elle contient « : »"))).ToList())).ToList();
        return new TestSuite(s.Id ?? s.Suite, s.Suite, s.Description, cases);
    }

    static T Read<T>(string file)
    {
        try { return Yaml.Deserialize<T>(File.ReadAllText(file)); }
        catch (YamlException e) { throw AppLoader.InvalidYaml(file, e); }
    }

    static TestStep? Step(object step) => step switch
    {
        string formula => new TestStep(null, formula),
        Dictionary<object, object> map when map.GetValueOrDefault("Formula") is string formula =>
            new TestStep(map.GetValueOrDefault("Description") as string, formula),
        _ => null,
    };
}
