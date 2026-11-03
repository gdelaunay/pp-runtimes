// Lignes en mémoire, partant des données de test ; la clé d'une ligne ne change pas
namespace PpCanvas.Data;

sealed class MemoryStore(string key, IEnumerable<IReadOnlyDictionary<string, object>> rows) : ITableStore
{
    readonly List<Dictionary<string, object>> _rows = [.. rows.Select(Copy)];

    public IReadOnlyList<IReadOnlyDictionary<string, object>> Read() => [.. _rows.Select(Copy)];

    public Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values)
    {
        var row = new Dictionary<string, object>(StringComparer.Ordinal);
        Apply(row, values);
        row.TryAdd(key, Guid.NewGuid());
        _rows.Add(row);
        return Task.FromResult<IReadOnlyDictionary<string, object>>(Copy(row));
    }

    public Task UpdateAsync(Guid id, IReadOnlyDictionary<string, object?> changes)
    {
        Apply(Find(id), changes.Where(c => c.Key != key));
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _rows.Remove(Find(id));
        return Task.CompletedTask;
    }

    // Le runtime n'écrit que des lignes de son cache, toujours présentes ici
    Dictionary<string, object> Find(Guid id) => _rows.FirstOrDefault(r => r.GetValueOrDefault(key) is Guid g && g == id)
        ?? throw new InvalidOperationException($"{key} {id} : ligne introuvable");

    static Dictionary<string, object> Copy(IReadOnlyDictionary<string, object> row) => new(row, StringComparer.Ordinal);

    static void Apply(Dictionary<string, object> row, IEnumerable<KeyValuePair<string, object?>> changes)
    {
        foreach (var (column, value) in changes)
            if (value == null) row.Remove(column);
            else row[column] = value;
    }
}
