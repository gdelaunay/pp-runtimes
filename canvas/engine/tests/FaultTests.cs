// Panne du moteur (exception inattendue pendant une évaluation) : rendue en erreur de formule, mais gardée dans
// Runtime.Faults — un IfError de l'app ne la fait pas disparaître ; le refus d'une source n'en est pas une
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class FaultTests
{
    sealed class Broken(Exception failure) : ITableStore
    {
        public IReadOnlyList<IReadOnlyDictionary<string, object>> Read(int limit) => [];
        public Task<Page> QueryAsync(TableQuery query, int size, string? next = null) => throw failure;
        public Task<double> AggregateAsync(TableQuery query, Aggregate aggregate, string? column) => throw failure;
        public Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values) => throw failure;
        public Task UpdateAsync(object key, IReadOnlyDictionary<string, object?> changes) => throw failure;
        public Task<bool> DeleteAsync(object key) => throw failure;
        public Task<byte[]?> ImageAsync(object key, string column, bool full) => throw failure;
        public IReadOnlyCollection<object> RelatedKeys(string navigation, object key, int limit) => [];
        public Task RelateAsync(string navigation, object key, object relatedKey) => throw failure;
        public Task UnrelateAsync(string navigation, object key, object relatedKey) => throw failure;
        public IReadOnlyList<SourceAttachment> Attachments(object key) => throw failure;
        public Task AttachAsync(object key, string name, string contentType, byte[] content) => throw failure;
        public Task DetachAsync(object key, string id) => throw failure;
    }

    const string Formula = "IfError(CountRows(Filter('Projets pp', Nom = \"p1\")), -1)";

    static Runtime Runtime(Exception failure) =>
        new(Fixtures.Load("Donnees"), [new Script(Formula)], RunContext.Empty with { Store = _ => new Broken(failure) });

    [Fact]
    public async Task UnexpectedExceptionIsKept()
    {
        var runtime = Runtime(new InvalidOperationException("boum"));
        Assert.Empty(runtime.Faults);
        await runtime.EvalAsync(null, Formula, false, null);
        Assert.Contains("boum", Assert.Single(runtime.Faults));
    }

    [Fact]
    public async Task RejectionIsAFormulaError()
    {
        var runtime = Runtime(new RejectedException("refusé"));
        Assert.Equal(-1d, Assert.IsType<NumberValue>(await runtime.EvalAsync(null, Formula, false, null)).Value);
        Assert.Empty(runtime.Faults);
    }
}
