// Lignes en mémoire, partant des données de test : une table Dataverse simulée. Comme Dataverse (vérifié en direct,
// DataverseTests) : lecture non déléguée plafonnée, agrégat refusé au-delà de ITableStore.MaxAggregateRows lignes, textes comparés sans tenir compte de la casse ni des accents, colonne vide
// différente de toute valeur, ni inférieure ni supérieure, triée avant les valeurs ; la clé d'une ligne ne change pas, ligne
// introuvable refusée.
using System.Globalization;

namespace PpCanvas.Data;

sealed class MemoryStore(string key, IEnumerable<IReadOnlyDictionary<string, object>> rows) : ITableStore
{
    readonly List<Dictionary<string, object>> _rows = [.. rows.Select(Copy)];

    public IReadOnlyList<IReadOnlyDictionary<string, object>> Read() => [.. _rows.Take(ITableStore.MaxRows).Select(Copy)];

    public Task<IReadOnlyList<IReadOnlyDictionary<string, object>>> QueryAsync(TableQuery query)
    {
        IEnumerable<Dictionary<string, object>> rows = _rows.Where(r => query.Where == null || Matches(query.Where, r));
        if (query.OrderBy.Count > 0) rows = rows.Order(Comparer<Dictionary<string, object>>.Create((a, b) => Compare(query.OrderBy, a, b)));
        return Task.FromResult<IReadOnlyList<IReadOnlyDictionary<string, object>>>([.. rows.Take(query.Top ?? ITableStore.MaxRows).Select(Copy)]);
    }

    public Task<double?> AggregateAsync(TableQuery query, Aggregate aggregate, string? column)
    {
        var rows = _rows.Where(r => query.Where == null || Matches(query.Where, r)).ToList();
        if (rows.Count > ITableStore.MaxAggregateRows) throw new RejectedException("AggregateQueryRecordLimit exceeded");
        var values = rows.Select(r => r.GetValueOrDefault(column ?? "")).OfType<double>().ToList();
        return Task.FromResult<double?>(aggregate switch
        {
            Aggregate.Count => Math.Min(rows.Count, query.Top ?? int.MaxValue),
            _ when values.Count == 0 => null,
            Aggregate.Sum => values.Sum(),
            Aggregate.Average => values.Average(),
            Aggregate.Min => values.Min(),
            _ => values.Max(),
        });
    }

    // Vide avant toute valeur, inversé en ordre décroissant
    static int Compare(IReadOnlyList<Order> orders, Dictionary<string, object> a, Dictionary<string, object> b)
    {
        foreach (var order in orders)
        {
            var (x, y) = (a.GetValueOrDefault(order.Column), b.GetValueOrDefault(order.Column));
            var result = x == null ? (y == null ? 0 : -1) : y == null ? 1 : Compare(x, y) ?? 0;
            if (result != 0) return order.Descending ? -result : result;
        }
        return 0;
    }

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

    Dictionary<string, object> Find(Guid id) => _rows.FirstOrDefault(r => r.GetValueOrDefault(key) is Guid g && g == id)
        ?? throw new RejectedException($"{id} : ligne introuvable");

    static Dictionary<string, object> Copy(IReadOnlyDictionary<string, object> row) => new(row, StringComparer.Ordinal);

    static void Apply(Dictionary<string, object> row, IEnumerable<KeyValuePair<string, object?>> changes)
    {
        foreach (var (column, value) in changes)
            if (value == null) row.Remove(column);
            else row[column] = value;
    }

    const CompareOptions Text = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    static bool Matches(Condition condition, IReadOnlyDictionary<string, object> row) => condition switch
    {
        All all => all.Conditions.All(c => Matches(c, row)),
        Any any => any.Conditions.Any(c => Matches(c, row)),
        Not not => !Matches(not.Condition, row),
        StartsWith s => row.GetValueOrDefault(s.Column) is string text
            && CultureInfo.InvariantCulture.CompareInfo.IsPrefix(text, s.Prefix, Text),
        Contains c => row.GetValueOrDefault(c.Column) is string text && CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, c.Text, Text) >= 0,
        Comparison { Value: null } c => row.ContainsKey(c.Column) == (c.Op == Op.Ne),
        Comparison { Op: Op.Ne } c when !row.ContainsKey(c.Column) => true,
        Comparison c => row.GetValueOrDefault(c.Column) is { } value && Compare(value, c.Value) is { } order && c.Op switch
        {
            Op.Eq => order == 0,
            Op.Ne => order != 0,
            Op.Lt => order < 0,
            Op.Le => order <= 0,
            Op.Gt => order > 0,
            _ => order >= 0,
        },
        _ => false,
    };

    static int? Compare(object value, object other) => (value, other) switch
    {
        (string a, string b) => string.Compare(a, b, CultureInfo.InvariantCulture, Text),
        (double a, double b) => a.CompareTo(b),
        (bool a, bool b) => a.CompareTo(b),
        (DateTime a, DateTime b) => a.CompareTo(b),
        (Guid a, Guid b) => a.CompareTo(b),
        _ => null,
    };
}
