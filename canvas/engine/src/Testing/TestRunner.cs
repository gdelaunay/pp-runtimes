// Exécution des tests Test Studio sur le runtime. Chaque cas part d'une app neuve (OnStart, écran de départ), joue
// OnTestCaseStart, ses étapes dans l'ordre (arrêt au premier Assert faux ou à la première erreur ; timers avancés après chaque
// étape, Execution/Runtime.Timers), puis OnTestCaseComplete.
// OnTestSuiteComplete après le dernier cas de la suite.
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Testing;

enum CaseStatus { Passed, Failed, Skipped }

// Step : numéro de l'étape en échec (1 pour la première). Launches : appels à Launch, sans effet
sealed record CaseReport(string Id, string Name, CaseStatus Status, int? Step, string? Message, TimeSpan Duration,
    IReadOnlyList<Trace> Traces, IReadOnlyList<string> Notifications, IReadOnlyList<string> Launches);
// Duration : cas et OnTestSuiteComplete compris. Error : échec de OnTestSuiteComplete
sealed record SuiteReport(string Id, string Name, IReadOnlyList<CaseReport> Cases)
{
    public TimeSpan Duration { get; init; }
    public string? Error { get; init; }
    public int Count(CaseStatus status) => Cases.Count(c => c.Status == status);
}

sealed class TestRunner
{
    // Enregistrements de résultat (champs de la doc Microsoft, Working with Test Studio), relevés dans Studio : TestCaseResult
    // dans OnTestCaseComplete seulement, TestSuiteResult dans OnTestSuiteComplete seulement
    static readonly RecordType TraceType = RecordType.Empty().Add("Message", FormulaType.String).Add("Timestamp", FormulaType.DateTime);

    static readonly RecordType TestCaseResult = RecordType.Empty()
        .Add("TestCaseName", FormulaType.String).Add("TestCaseDescription", FormulaType.String).Add("TestCaseId", FormulaType.String)
        .Add("TestSuiteName", FormulaType.String).Add("TestSuiteDescription", FormulaType.String).Add("TestSuiteId", FormulaType.String)
        .Add("StartTime", FormulaType.DateTime).Add("EndTime", FormulaType.DateTime)
        .Add("Traces", TraceType.ToTable())
        .Add("Success", FormulaType.Boolean).Add("TestFailureMessage", FormulaType.String);

    static readonly RecordType TestSuiteResult = RecordType.Empty()
        .Add("TestSuiteName", FormulaType.String).Add("TestSuiteDescription", FormulaType.String).Add("TestSuiteId", FormulaType.String)
        .Add("StartTime", FormulaType.DateTime).Add("EndTime", FormulaType.DateTime)
        .Add("TestsPassed", FormulaType.Number).Add("TestsFailed", FormulaType.Number);

    readonly AppTests _tests;
    readonly Runtime _runtime;

    // Verify : cache des valeurs vérifié après chaque action (Execution/Runtime.Recalc), écarts dans Inconsistencies
    public TestRunner(CanvasApp app, AppTests tests, bool verify = false)
    {
        _tests = tests;
        // Les formules des tests participent à l'inférence des types (Set dans une étape…)
        var scripts = tests.Suites.SelectMany(s => s.Cases).SelectMany(c => c.Steps).Select(s => new Script(s.Formula))
            .Concat(tests.Properties.Select(p => new Script(p.Value, Locals(p.Key))));
        _runtime = new Runtime(app, scripts, tests.Context) { Verify = verify };
    }

    public IReadOnlyList<string> Inconsistencies => _runtime.Inconsistencies;

    static RecordType? Locals(string property) => property switch
    {
        "OnTestCaseComplete" => RecordType.Empty().Add("TestCaseResult", TestCaseResult),
        "OnTestSuiteComplete" => RecordType.Empty().Add("TestSuiteResult", TestSuiteResult),
        _ => null,
    };

    string? Property(string name) => _tests.Properties.GetValueOrDefault(name);

    public async Task<List<SuiteReport>> RunAsync()
    {
        var reports = new List<SuiteReport>();
        foreach (var suite in _tests.Suites)
        {
            var start = DateTime.UtcNow;
            var cases = new List<CaseReport>();
            foreach (var c in suite.Cases) cases.Add(await RunCaseAsync(suite, c));
            var report = new SuiteReport(suite.Id, suite.Name, cases);
            string? error = null;
            if (Property("OnTestSuiteComplete") is { } onComplete)
            {
                var result = FormulaValue.NewRecordFromFields(TestSuiteResult,
                    new NamedValue("TestSuiteName", FormulaValue.New(suite.Name)),
                    new NamedValue("TestSuiteDescription", FormulaValue.New(suite.Description ?? "")),
                    new NamedValue("TestSuiteId", FormulaValue.New(suite.Id)),
                    new NamedValue("StartTime", FormulaValue.New(start)),
                    new NamedValue("EndTime", FormulaValue.New(DateTime.UtcNow)),
                    new NamedValue("TestsPassed", FormulaValue.New((double)report.Count(CaseStatus.Passed))),
                    new NamedValue("TestsFailed", FormulaValue.New((double)report.Count(CaseStatus.Failed))));
                if (await _runtime.EvalAsync(null, onComplete, true, null, Local("TestSuiteResult", result)) is ErrorValue e)
                    error = $"OnTestSuiteComplete : {Runtime.Errors(e)}";
            }
            reports.Add(report with { Duration = DateTime.UtcNow - start, Error = error });
        }
        return reports;
    }

    async Task<CaseReport> RunCaseAsync(TestSuite suite, TestCase c)
    {
        _runtime.Reset();
        var start = DateTime.UtcNow;
        CaseReport Report(CaseStatus status, int? step, string? message) =>
            new(c.Id, c.Name, status, step, message, DateTime.UtcNow - start,
                [.. _runtime.Traces], [.. _runtime.Notifications], [.. _runtime.Launches]);

        // Cas sans étape : non jouable dans Test Studio
        if (c.Steps.Count == 0) return Report(CaseStatus.Skipped, null, T($"aucune étape"));

        int? failedStep = null;
        string? failure = null;
        if (await _runtime.StartAsync() is { } startError) failure = T($"démarrage de l'app : {startError}");
        else if (Property("OnTestCaseStart") is { } onStart && Failure(await _runtime.EvalAsync(null, onStart, true, null)) is { } e)
            failure = $"OnTestCaseStart : {e}";
        else
            for (var i = 0; i < c.Steps.Count; i++)
                if ((Failure(await _runtime.EvalAsync(null, c.Steps[i].Formula, true, null)) ?? Failure(await _runtime.AdvanceTimersAsync())) is { } message)
                {
                    (failedStep, failure) = (i + 1, message);
                    break;
                }

        if (Property("OnTestCaseComplete") is { } onComplete)
        {
            var traces = _runtime.Traces.Select(t => FormulaValue.NewRecordFromFields(TraceType,
                new NamedValue("Message", FormulaValue.New(t.Message)), new NamedValue("Timestamp", FormulaValue.New(t.Timestamp))));
            var result = FormulaValue.NewRecordFromFields(TestCaseResult,
                new NamedValue("TestCaseName", FormulaValue.New(c.Name)),
                new NamedValue("TestCaseDescription", FormulaValue.New(c.Description ?? "")),
                new NamedValue("TestCaseId", FormulaValue.New(c.Id)),
                new NamedValue("TestSuiteName", FormulaValue.New(suite.Name)),
                new NamedValue("TestSuiteDescription", FormulaValue.New(suite.Description ?? "")),
                new NamedValue("TestSuiteId", FormulaValue.New(suite.Id)),
                new NamedValue("StartTime", FormulaValue.New(start)),
                new NamedValue("EndTime", FormulaValue.New(DateTime.UtcNow)),
                new NamedValue("Traces", FormulaValue.NewTable(TraceType, traces)),
                new NamedValue("Success", FormulaValue.New(failure == null)),
                new NamedValue("TestFailureMessage", FormulaValue.New(failure ?? "")));
            // Échec de OnTestCaseComplete : signalé sur le cas, s'il avait réussi
            if (await _runtime.EvalAsync(null, onComplete, true, null, Local("TestCaseResult", result)) is ErrorValue error && failure == null)
                failure = $"OnTestCaseComplete : {Runtime.Errors(error)}";
        }
        // Panne du moteur pendant le cas : un IfError de l'app a pu l'avaler, le cas échoue quand même
        if (failure == null && _runtime.Faults.Count > 0) failure = T($"panne du moteur : {_runtime.Faults[0]}");
        return Report(failure == null ? CaseStatus.Passed : CaseStatus.Failed, failedStep, failure);
    }

    // Échec d'une formule : erreur d'évaluation ou Assert faux (le premier message)
    string? Failure(FormulaValue value)
    {
        if (value is ErrorValue error) return Runtime.Errors(error);
        return _runtime.AssertFailures.Count > 0 ? _runtime.AssertFailures[0] : null;
    }

    static RecordValue Local(string name, RecordValue value) => FormulaValue.NewRecordFromFields(new NamedValue(name, value));
}
