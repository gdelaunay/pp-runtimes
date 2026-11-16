// Rapport JUnit (XML) des suites, pour la CI : une suite Test Studio par <testsuite>, un cas par <testcase> (classname : la
// suite). Cas en échec : <failure>, ignoré : <skipped>. Traces, notifications et Launch du cas dans <system-out>. Échec de
// OnTestSuiteComplete : cas « OnTestSuiteComplete » en <error>, pour qu'il apparaisse dans la CI.
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace PpCanvas.Testing;

static class JUnitReport
{
    public static void Write(IReadOnlyList<SuiteReport> suites, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var writer = XmlWriter.Create(path, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) });
        Build(suites).Save(writer);
    }

    public static XDocument Build(IReadOnlyList<SuiteReport> suites)
    {
        var elements = suites.Select(Suite).ToList();
        var root = new XElement("testsuites", Counts(elements), Time(suites.Sum(s => s.Duration.TotalSeconds)), elements);
        foreach (var attribute in root.Descendants().Attributes()) attribute.Value = XmlText(attribute.Value);
        foreach (var text in root.DescendantNodes().OfType<XText>()) text.Value = XmlText(text.Value);
        return new XDocument(root);
    }

    static XElement Suite(SuiteReport suite)
    {
        var cases = suite.Cases.Select(c => Case(suite, c)).ToList();
        if (suite.Error != null)
            cases.Add(new XElement("testcase", new XAttribute("name", "OnTestSuiteComplete"), new XAttribute("classname", suite.Name),
                Time(0), new XElement("error", new XAttribute("message", suite.Error))));
        return new XElement("testsuite", new XAttribute("name", suite.Name), Counts(cases), Time(suite.Duration.TotalSeconds), cases);
    }

    static XElement Case(SuiteReport suite, CaseReport c)
    {
        var element = new XElement("testcase", new XAttribute("name", c.Name), new XAttribute("classname", suite.Name),
            Time(c.Duration.TotalSeconds));
        if (c.Status == CaseStatus.Failed)
            element.Add(new XElement("failure", new XAttribute("message", c.Step != null ? T($"étape {c.Step} : {c.Message}") : c.Message ?? "")));
        else if (c.Status == CaseStatus.Skipped)
            element.Add(new XElement("skipped", new XAttribute("message", c.Message ?? "")));
        var output = c.Traces.Select(t => $"Trace : {t.Message}")
            .Concat(c.Notifications.Select(n => $"Notify : {n}"))
            .Concat(c.Launches.Select(l => $"Launch : {l}"))
            .ToList();
        if (output.Count > 0) element.Add(new XElement("system-out", string.Join("\n", output)));
        return element;
    }

    static XAttribute[] Counts(List<XElement> elements)
    {
        var cases = elements.SelectMany(e => e.DescendantsAndSelf("testcase")).ToList();
        int Count(string outcome) => cases.Count(c => c.Element(outcome) != null);
        return [new("tests", cases.Count), new("failures", Count("failure")), new("errors", Count("error")), new("skipped", Count("skipped"))];
    }

    static XAttribute Time(double seconds) => new("time", seconds.ToString("0.###", CultureInfo.InvariantCulture));

    // Caractères interdits en XML 1.0 (Char(1) dans une trace…) retirés, sinon l'écriture du rapport échoue
    static string XmlText(string text)
    {
        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
            if (XmlConvert.IsXmlChar(text[i])) result.Append(text[i]);
            else if (i + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[i + 1], text[i])) result.Append(text, i++, 2);
        return result.ToString();
    }
}
