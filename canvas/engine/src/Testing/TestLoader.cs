// Tests Test Studio d'une app : tests/<suite>.yaml (une suite par fichier) et tests/_app.yaml (propriétés globales :
// OnTestCaseStart, OnTestCaseComplete, OnTestSuiteComplete). Format : docs/tests.md de pp-toolkit.
// Sans Id, une suite ou un cas est identifié par son nom.
using PpCanvas.Loading;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace PpCanvas.Testing;

sealed record AppTests(IReadOnlyDictionary<string, string> Properties, IReadOnlyList<TestSuite> Suites);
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

    public static AppTests Load(string appDir)
    {
        var dir = Path.Combine(appDir, "tests");
        if (!Directory.Exists(dir)) return new AppTests(new Dictionary<string, string>(), []);
        var app = Path.Combine(dir, "_app.yaml");
        var properties = File.Exists(app) ? Read<Dictionary<string, string>?>(app) : null;
        var suites = Directory.EnumerateFiles(dir, "*.yaml").Where(f => f != app).Order(StringComparer.Ordinal).Select(Suite).ToList();
        return new AppTests(properties ?? [], suites);
    }

    static TestSuite Suite(string file)
    {
        var s = Read<SuiteFile?>(file);
        if (s?.Suite == null) throw new InvalidDataException($"tests/{Path.GetFileName(file)} : Suite attendu");
        var cases = (s.Cases ?? []).Select(c => new TestCase(c.Id ?? c.Name ?? "", c.Name ?? "", c.Description,
            (c.Steps ?? []).Select((step, i) => Step(step) ?? throw new InvalidDataException(
                $"tests/{Path.GetFileName(file)}, cas « {c.Name} », étape {i + 1} : formule attendue (texte, ou Formula), à mettre entre guillemets ou en bloc |- si elle contient « : »")).ToList())).ToList();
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
