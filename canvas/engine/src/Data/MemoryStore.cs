// Lignes en mémoire, partant des données de test : une table Dataverse ou celle d'un connecteur tabulaire simulée. Comme la
// source (vérifié en direct, DataverseTests, SharePointTests et TabularTests) : lecture non déléguée plafonnée, agrégat refusé
// au-delà de ITableStore.MaxAggregateRows lignes, textes comparés sans tenir compte de la casse, ni des accents dans Dataverse
// (les connecteurs tabulaires en tiennent compte), colonne vide différente de toute valeur, ni inférieure ni supérieure, triée
// avant les valeurs ; la clé d'une ligne ne change pas (générée à l'ajout : GUID dans Dataverse, numéro suivant, ou texte pour
// un tableau Excel) ; ligne absente : créée avec sa clé à la modification (upsert, comme Dataverse ; refusée pour un connecteur
// tabulaire), `false` à la suppression.
// Propriétaire (ownerid) d'une table Dataverse : l'utilisateur courant (owner), pour les lignes qui n'en ont pas et à l'ajout.
using System.Globalization;
using PpCanvas.Model;

namespace PpCanvas.Data;

sealed class MemoryStore(DataSource source, IEnumerable<IReadOnlyDictionary<string, object>> rows, Guid? owner = null,
    Associations? associations = null, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? optionValues = null) : ITableStore
{
    // Choix triés sur la valeur de l'option, comme Dataverse (relevé) : libellé → valeur, par colonne choix
    readonly Dictionary<string, Dictionary<string, double>> _choices = source.Columns!
        .Where(c => c.Type == ColumnType.Choice && c.OptionSet != null && optionValues?.ContainsKey(c.OptionSet) == true)
        .ToDictionary(c => c.Name, c => optionValues![c.OptionSet!]
            .Where(o => double.TryParse(o.Key, CultureInfo.InvariantCulture, out _))
            .GroupBy(o => o.Value).ToDictionary(g => g.Key, g => double.Parse(g.First().Key, CultureInfo.InvariantCulture)));

    readonly string _key = source.PrimaryKey!;
    readonly Guid? _owner = OwnerOf(source, owner);
    readonly List<Dictionary<string, object>> _rows = [.. rows.Select(r => Owned(Copy(r), OwnerOf(source, owner)))];
    readonly CompareOptions _text = source.Tabular == null ? CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace : CompareOptions.IgnoreCase;

    public IReadOnlyList<IReadOnlyDictionary<string, object>> Read(int limit) => [.. _rows.Take(limit).Select(Copy)];

    // Jeton : position de la page suivante
    public Task<Page> QueryAsync(TableQuery query, int size, string? next = null)
    {
        IEnumerable<Dictionary<string, object>> rows = _rows.Where(r => query.Where == null || Matches(query.Where, r));
        if (query.OrderBy.Count > 0) rows = rows.Order(Comparer<Dictionary<string, object>>.Create((a, b) => Compare(query.OrderBy, a, b)));
        if (query.Top is { } top) return Task.FromResult(new Page([.. rows.Take(top).Select(Copy)], null));
        var skip = next == null ? 0 : int.Parse(next, CultureInfo.InvariantCulture);
        var page = rows.Skip(skip).Take(size + 1).ToList();
        return Task.FromResult(new Page([.. page.Take(size).Select(Copy)],
            page.Count > size ? (skip + size).ToString(CultureInfo.InvariantCulture) : null));
    }

    public Task<double> AggregateAsync(TableQuery query, Aggregate aggregate, string? column)
    {
        var rows = _rows.Where(r => query.Where == null || Matches(query.Where, r)).ToList();
        // Table entière : décompte sans plafond (Dataverse le lit dans son cache), exact ici
        var whole = aggregate == Aggregate.Count && query.Where == null && query.Top == null;
        if (rows.Count > ITableStore.MaxAggregateRows && !whole) throw new RejectedException("AggregateQueryRecordLimit exceeded");
        var values = rows.Select(r => r.GetValueOrDefault(column ?? "")).OfType<double>().ToList();
        return Task.FromResult(aggregate switch
        {
            Aggregate.Count => Math.Min(rows.Count, query.Top ?? int.MaxValue),
            _ when values.Count == 0 => 0,
            Aggregate.Sum => values.Sum(),
            Aggregate.Average => source.Columns!.First(c => c.Name == column).Integer ? Math.Truncate(values.Average()) : values.Average(),
            Aggregate.Min => values.Min(),
            _ => values.Max(),
        });
    }

    // Vide avant toute valeur, inversé en ordre décroissant
    int Compare(IReadOnlyList<Order> orders, Dictionary<string, object> a, Dictionary<string, object> b)
    {
        foreach (var order in orders)
        {
            var (x, y) = (a.GetValueOrDefault(order.Column), b.GetValueOrDefault(order.Column));
            if (_choices.TryGetValue(order.Column, out var options))
                (x, y) = (x is string l1 && options.TryGetValue(l1, out var v1) ? v1 : x, y is string l2 && options.TryGetValue(l2, out var v2) ? v2 : y);
            var result = x == null ? (y == null ? 0 : -1) : y == null ? 1 : Compare(x, y) ?? 0;
            if (result != 0) return order.Descending ? -result : result;
        }
        return 0;
    }

    public Task<IReadOnlyDictionary<string, object>> InsertAsync(IReadOnlyDictionary<string, object?> values)
    {
        var row = new Dictionary<string, object>(StringComparer.Ordinal);
        Apply(row, values);
        Owned(row, _owner);
        row.TryAdd(_key, source.Tabular == null ? Guid.NewGuid()
            : source.Columns!.First(c => c.Name == _key).Type == ColumnType.Text ? Guid.NewGuid().ToString("N")
            : _rows.Select(r => r.GetValueOrDefault(_key)).OfType<double>().DefaultIfEmpty().Max() + 1);
        _rows.Add(row);
        return Task.FromResult<IReadOnlyDictionary<string, object>>(Copy(row));
    }

    // Ligne absente : créée avec sa clé (PATCH d'une ligne introuvable : upsert, comme Dataverse) ; connecteur tabulaire : refusée
    public Task UpdateAsync(object id, IReadOnlyDictionary<string, object?> changes)
    {
        if (Find(id) is not { } row)
        {
            if (source.Tabular != null) throw new RejectedException(T($"{source.Name} : {id} : ligne introuvable"));
            _rows.Add(row = Owned(new Dictionary<string, object>(StringComparer.Ordinal) { [_key] = id }, _owner));
        }
        Apply(row, changes.Where(c => c.Key != _key));
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(object id)
    {
        if (Find(id) is not { } row) return Task.FromResult(false);
        _rows.Remove(row);
        if (associations != null && id is Guid key)
            foreach (var relation in source.Columns!.Select(c => c.NtoN).OfType<ManyToMany>()) associations.RemoveRow(relation, key);
        return Task.FromResult(true);
    }

    Dictionary<string, object>? Find(object id) => _rows.FirstOrDefault(r => Equals(r.GetValueOrDefault(_key), id));

    // Images en mémoire : la valeur de la colonne porte l'image (texte ou octets), jamais de SourceImage
    public Task<byte[]?> ImageAsync(object key, string column, bool full) =>
        throw new NotSupportedException(T($"{source.Name} : image téléchargée à part non prise en charge en mémoire"));

    // ---- Pièces jointes, en mémoire : par ligne, dans l'ordre d'ajout ----

    readonly Dictionary<object, List<SourceAttachment>> _attachments = [];

    public IReadOnlyList<SourceAttachment> Attachments(object key) => [.. _attachments.GetValueOrDefault(key) ?? []];

    public Task AttachAsync(object key, string name, string contentType, byte[] content)
    {
        var id = Guid.NewGuid().ToString();
        (_attachments.TryGetValue(key, out var list) ? list : _attachments[key] = []).Add(new SourceAttachment(id, name, $"memory:{id}"));
        return Task.CompletedTask;
    }

    public Task DetachAsync(object key, string id)
    {
        _attachments.GetValueOrDefault(key)?.RemoveAll(a => a.Id == id);
        return Task.CompletedTask;
    }

    // ---- Relations N-N (suivi des associations, partagé entre les deux tables du rapport) ----

    ManyToMany Relation(string navigation) =>
        source.Columns!.FirstOrDefault(c => c.Type == ColumnType.ManyToMany &&c.Name == navigation)?.NtoN
        ?? throw new NotSupportedException(T($"{source.Name} : {navigation} : relation N-N inconnue"));

    public IReadOnlyCollection<object> RelatedKeys(string navigation, object key, int limit) =>
        associations == null ? []
            : [.. associations.Linked(Relation(navigation), (Guid)key).Take(limit).Select(id => (object)id)];

    // Déjà associée : sans effet (comme au player)
    public Task RelateAsync(string navigation, object key, object relatedKey)
    {
        var relation = Relation(navigation);
        if (associations == null) throw new NotSupportedException(T($"{source.Name} : pas de suivi des associations N-N"));
        associations.Relate(relation, (Guid)key, (Guid)relatedKey);
        return Task.CompletedTask;
    }

    // Non associée : sans effet (comme Dataverse)
    public Task UnrelateAsync(string navigation, object key, object relatedKey)
    {
        if (associations != null) associations.Unrelate(Relation(navigation), (Guid)key, (Guid)relatedKey);
        return Task.CompletedTask;
    }

    static Dictionary<string, object> Copy(IReadOnlyDictionary<string, object> row) => new(row, StringComparer.Ordinal);

    static Guid? OwnerOf(DataSource source, Guid? owner) =>
        source.Tabular == null && source.Columns!.Any(c => c.Name == "ownerid") ? owner : null;

    static Dictionary<string, object> Owned(Dictionary<string, object> row, Guid? owner)
    {
        if (owner is { } id) row.TryAdd("ownerid", id);
        return row;
    }

    static void Apply(Dictionary<string, object> row, IEnumerable<KeyValuePair<string, object?>> changes)
    {
        foreach (var (column, value) in changes)
            if (value == null) row.Remove(column);
            else row[column] = value;
    }

    bool Matches(Condition condition, IReadOnlyDictionary<string, object> row) => condition switch
    {
        All all => all.Conditions.All(c => Matches(c, row)),
        Any any => any.Conditions.Any(c => Matches(c, row)),
        Not not => !Matches(not.Condition, row),
        StartsWith s => row.GetValueOrDefault(s.Column) is string text
            && CultureInfo.InvariantCulture.CompareInfo.IsPrefix(text, s.Prefix, _text),
        Contains c => row.GetValueOrDefault(c.Column) is string text && CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, c.Text, _text) >= 0,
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
        _ => throw new NotSupportedException(condition.ToString()),
    };

    int? Compare(object value, object other) => (value, other) switch
    {
        (string a, string b) => string.Compare(a, b, CultureInfo.InvariantCulture, _text),
        (double a, double b) => a.CompareTo(b),
        (bool a, bool b) => a.CompareTo(b),
        (DateTime a, DateTime b) => a.CompareTo(b),
        (Guid a, Guid b) => a.CompareTo(b),
        _ => null,
    };
}
