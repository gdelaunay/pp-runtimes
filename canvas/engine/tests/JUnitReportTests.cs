// Rapport JUnit : comptes, issue de chaque cas, sorties, échec de OnTestSuiteComplete, caractères interdits en XML
using System.Xml.Linq;
using PpCanvas.Execution;
using PpCanvas.Testing;

namespace PpCanvas.Tests;

public class JUnitReportTests
{
    static CaseReport Case(string name, CaseStatus status, int? step = null, string? message = null, string[]? traces = null) =>
        new("id", name, status, step, message, TimeSpan.FromMilliseconds(1500),
            [.. (traces ?? []).Select(t => new Trace(t, DateTime.UtcNow))], ["notifié"], []);

    static readonly XElement Root = JUnitReport.Build([
        new SuiteReport("a", "Suite A", [
            Case("Réussi", CaseStatus.Passed, traces: ["début", "fin\u0001 😀"]),
            Case("Échoué", CaseStatus.Failed, 2, "Assert faux"),
            Case("Ignoré", CaseStatus.Skipped, message: "aucune étape"),
        ]) { Duration = TimeSpan.FromSeconds(5) },
        new SuiteReport("b", "Suite B", [Case("Seul", CaseStatus.Passed)]) { Error = "OnTestSuiteComplete : erreur" },
    ]).Root!;

    static XElement TestCase(string name) => Root.Descendants("testcase").Single(c => (string?)c.Attribute("name") == name);

    [Fact]
    public void Counts()
    {
        Assert.Equal(["5", "1", "1", "1", "5"],
            new[] { "tests", "failures", "errors", "skipped", "time" }.Select(a => (string?)Root.Attribute(a)));
        var suite = Root.Elements("testsuite").First();
        Assert.Equal(["Suite A", "3", "1", "0", "1", "5"],
            new[] { "name", "tests", "failures", "errors", "skipped", "time" }.Select(a => (string?)suite.Attribute(a)));
    }

    [Fact]
    public void Outcomes()
    {
        Assert.Equal(["system-out"], TestCase("Réussi").Elements().Select(e => e.Name.LocalName));
        Assert.Equal("étape 2 : Assert faux", (string?)TestCase("Échoué").Element("failure")?.Attribute("message"));
        Assert.Equal("aucune étape", (string?)TestCase("Ignoré").Element("skipped")?.Attribute("message"));
        Assert.Equal("Suite A", (string?)TestCase("Réussi").Attribute("classname"));
        Assert.Equal("1.5", (string?)TestCase("Réussi").Attribute("time"));
    }

    // Traces et notifications dans system-out ; caractère de contrôle retiré, emoji gardé
    [Fact]
    public void Output() =>
        Assert.Equal("Trace : début\nTrace : fin 😀\nNotify : notifié", TestCase("Réussi").Element("system-out")?.Value);

    [Fact]
    public void SuiteError()
    {
        var error = TestCase("OnTestSuiteComplete");
        Assert.Equal("Suite B", (string?)error.Attribute("classname"));
        Assert.Equal("OnTestSuiteComplete : erreur", (string?)error.Element("error")?.Attribute("message"));
    }
}
