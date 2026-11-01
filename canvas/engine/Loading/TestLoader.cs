// Tests Test Studio de l'app : tests/<suite>.yaml (une suite par fichier) et tests/_app.yaml (propriétés globales).
// Format : docs/tests.md de pp-toolkit. Sans Id, une suite ou un cas est identifié par son nom.
using YamlDotNet.Serialization;

namespace PpFx;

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

    public static (Dictionary<string, string>? Properties, List<TestSuite> Suites) Load(string appDir)
    {
        var dir = Path.Combine(appDir, "tests");
        if (!Directory.Exists(dir)) return (null, []);
        var app = Path.Combine(dir, "_app.yaml");
        var properties = File.Exists(app) ? Yaml.Deserialize<Dictionary<string, string>>(File.ReadAllText(app)) : null;
        var suites = Directory.EnumerateFiles(dir, "*.yaml").Where(f => f != app).Order(StringComparer.Ordinal).Select(file =>
        {
            var s = Yaml.Deserialize<SuiteFile>(File.ReadAllText(file)) ?? new();
            if (s.Suite == null) throw new InvalidDataException($"tests/{Path.GetFileName(file)} : Suite attendu");
            return new TestSuite(s.Id ?? s.Suite, s.Suite, s.Description, (s.Cases ?? []).Select(c => new TestCase(
                c.Id ?? c.Name ?? "", c.Name ?? "", c.Description, (c.Steps ?? []).Select(Step).ToList())).ToList());
        }).ToList();
        return (properties, suites);
    }

    static TestStep Step(object step) => step switch
    {
        string formula => new TestStep(null, formula),
        Dictionary<object, object> map => new TestStep(map.GetValueOrDefault("Description") as string, map.GetValueOrDefault("Formula") as string ?? ""),
        _ => throw new InvalidDataException($"étape de test invalide : {step}"),
    };
}
